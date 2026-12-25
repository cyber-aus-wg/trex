using System.Security.Claims;
using CyberAus.Trex;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R03 · T11: runs are host-owned and independent of the caller. State transitions,
/// progress, cancellation, partial completion and duplicate submissions.</summary>
public sealed class CoordinatorTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-runs-").FullName;

    private static Configuration BaseConfiguration() => new()
    {
        Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org", Website = "example.org" },
        Infrastructure = new Infrastructure { Scope = "www.example.org", Exclusions = ["staging.example.org"] },
    };

    private sealed class FixedSource : IInventorySource
    {
        public int Calls { get; private set; }
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration)
        {
            Calls++;
            return new[]
            {
                new InventoryObservation("configuration", "example.org:443", "service", "Website", null, 443, "https", null, ObservationConfidence.Observed, true),
                new InventoryObservation("imported-nmap", "db.example.org:5432", "database", "Database", "203.0.113.30", 5432, "postgres", null, ObservationConfidence.Observed, true),
            };
        }
    }

    private static IAreaEvaluator PassingEvaluator(string area)
    {
        var evaluator = Substitute.For<IAreaEvaluator>();
        evaluator.Area.Returns(area);
        evaluator.Evaluate(Arg.Any<ReconciledComponent>(), Arg.Any<IReadOnlyDictionary<string, string>>())
            .Returns(call => new AreaOutcome(area, call.Arg<ReconciledComponent>().IdentityKey,
                AreaStatus.Passed, Array.Empty<string>(), null, "ok"));
        return evaluator;
    }

    private AssessmentCoordinator NewCoordinator(FixedSource? source = null, params IAreaEvaluator[] evaluators) =>
        new(source is null ? new IInventorySource[] { new FixedSource() } : new IInventorySource[] { source },
            evaluators.Length == 0 ? new IAreaEvaluator[] { PassingEvaluator("infrastructure") } : evaluators,
            new FileAssessmentRunStore(_root), () => DateTimeOffset.UtcNow,
            NullLogger<AssessmentCoordinator>.Instance);

    private static async Task WaitForTerminal(AssessmentCoordinator coordinator, string runId)
    {
        for (var i = 0; i < 100; i++)
        {
            var progress = await coordinator.GetAsync(runId);
            if (progress is { Status: AssessmentStatus.Completed or AssessmentStatus.Failed or AssessmentStatus.Cancelled })
            {
                return;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("Run did not reach a terminal state.");
    }

    [Fact]
    public async Task InvalidConfigurationFailsWithoutConsultingSources()
    {
        var source = new FixedSource();
        var configuration = BaseConfiguration();
        configuration.Infrastructure.Scope = string.Empty;
        var progress = await NewCoordinator(source).RunAsync(configuration);
        progress.Status.ShouldBe(AssessmentStatus.Failed);
        source.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task RunStartsInBackgroundAndReportsMeasurableProgress()
    {
        var coordinator = NewCoordinator();
        var initial = await coordinator.RunAsync(BaseConfiguration());
        initial.Status.ShouldBe(AssessmentStatus.InProgress);
        initial.Progress.ShouldBeNull("progress is not measurable until the plan is built");

        await WaitForTerminal(coordinator, initial.AssessmentId);
        var final = await coordinator.GetAsync(initial.AssessmentId);
        final!.Status.ShouldBe(AssessmentStatus.Completed);
        final.Progress.ShouldBe(100);
        final.Groups.Count.ShouldBe(2, "one group per component");
    }

    [Fact]
    public async Task DuplicateSubmissionReturnsTheInFlightRun()
    {
        var source = new FixedSource();
        var slow = Substitute.For<IAreaEvaluator>();
        slow.Area.Returns("infrastructure");
        slow.Evaluate(Arg.Any<ReconciledComponent>(), Arg.Any<IReadOnlyDictionary<string, string>>())
            .Returns(_ =>
            {
                Thread.Sleep(400);
                return new AreaOutcome("infrastructure", "example.org:443", AreaStatus.Passed,
                    Array.Empty<string>(), null, "ok");
            });
        var coordinator = NewCoordinator(source, slow);
        var first = await coordinator.RunAsync(BaseConfiguration());
        var second = await coordinator.RunAsync(BaseConfiguration());
        second.AssessmentId.ShouldBe(first.AssessmentId);
        source.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task PartialCompletionRetainsCompletedGroups()
    {
        var failing = Substitute.For<IAreaEvaluator>();
        failing.Area.Returns("software");
        failing.Evaluate(Arg.Any<ReconciledComponent>(), Arg.Any<IReadOnlyDictionary<string, string>>())
            .Returns(call => new AreaOutcome("software", call.Arg<ReconciledComponent>().IdentityKey,
                AreaStatus.Failed, Array.Empty<string>(), null, "vulnerabilities found"));

        var coordinator = NewCoordinator(evaluators: [PassingEvaluator("infrastructure"), failing]);
        var started = await coordinator.RunAsync(BaseConfiguration());
        await WaitForTerminal(coordinator, started.AssessmentId);
        var final = await coordinator.GetAsync(started.AssessmentId);
        final!.Status.ShouldBe(AssessmentStatus.Failed);
        final.HasResults.ShouldBeTrue();
        final.Groups.Select(g => g.Name).ShouldContain("infrastructure");
        final.Groups.Select(g => g.Name).ShouldContain("software");
    }

    [Fact]
    public async Task CancellationAfterCompletionRetainsCompletedEvidence()
    {
        var slow = Substitute.For<IAreaEvaluator>();
        slow.Area.Returns("software");
        slow.Evaluate(Arg.Any<ReconciledComponent>(), Arg.Any<IReadOnlyDictionary<string, string>>())
            .Returns(_ =>
            {
                Thread.Sleep(800);
                return new AreaOutcome("software", "db.example.org:5432", AreaStatus.Passed,
                    Array.Empty<string>(), null, "ok");
            });

        var coordinator = NewCoordinator(evaluators: [PassingEvaluator("infrastructure"), slow]);
        var started = await coordinator.RunAsync(BaseConfiguration());
        await Task.Delay(150);
        await coordinator.CancelAsync(started.AssessmentId);
        await WaitForTerminal(coordinator, started.AssessmentId);
        var final = await coordinator.GetAsync(started.AssessmentId);
        final!.Status.ShouldBe(AssessmentStatus.Cancelled);
        final.Groups.ShouldContain(g => g.Name == "infrastructure" && g.Status == ExecutionStatus.Completed);
    }

    [Fact]
    public async Task DeniedAccessNeverReachesTheCoordinator()
    {
        var coordinator = Substitute.For<IAssessmentCoordinator>();
        var configurations = new ConfigurationService(
            Substitute.For<IConfigurationProvider>(), new ClaimsAccessPolicy(new AccessOptions { RequiredClaimType = "role", RequiredClaimValue = "assessor" }),
            NullLogger<ConfigurationService>.Instance);
        var assessments = new AssessmentService(configurations, new ClaimsAccessPolicy(new AccessOptions { RequiredClaimType = "role", RequiredClaimValue = "assessor" }),
            NullLogger<AssessmentService>.Instance, coordinator: coordinator);
        var caller = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("role", "viewer") }, "test"));

        var result = await assessments.RunAsync(caller, authorisationAcknowledged: true);

        result.Status.ShouldBe(OperationStatus.Denied);
        await coordinator.DidNotReceive().RunAsync(Arg.Any<Configuration>(), Arg.Any<IProgress<AssessmentProgress>?>(), Arg.Any<CancellationToken>());
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
