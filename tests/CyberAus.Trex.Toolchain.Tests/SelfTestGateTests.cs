using CyberAus.Trex;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R03 · T07: the acceptance gate rejects zero selections, missing evidence, stale
/// versions, skipped tools, evidence without a retained reference and failed conversions.</summary>
public sealed class SelfTestGateTests
{
    private static string Fixtures => Path.Combine(AppContext.BaseDirectory, "fixtures", "tools");

    private readonly IToolchainVerifier _verifier = Substitute.For<IToolchainVerifier>();
    private readonly IToolRunner _runner = Substitute.For<IToolRunner>();
    private readonly IProcessRunner _processRunner = Substitute.For<IProcessRunner>();
    private readonly IEvidenceStore _store = Substitute.For<IEvidenceStore>();

    private ToolchainSelfTest NewSelfTest(string? fixturesRoot = null) => new(_verifier, _runner, _processRunner, _store,
        new IToolAdapter[] { new TrivyAdapter(), new SyftAdapter(), new OsvScannerAdapter(), new GitleaksAdapter(),
            new NaabuAdapter(), new ConftestAdapter(), new GossAdapter(), new NmapXmlAdapter(), new CheckovAdapter() },
        fixturesRoot ?? Fixtures, () => new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero));

    /// <summary>The saf fake writes a legacy profiles/controls document to the -o path, as SAF 1.8.0 does.</summary>
    private void ArrangeSafSuccess() =>
        _processRunner.RunAsync("saf", Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var args = call.ArgAt<IReadOnlyList<string>>(1);
                var outputPath = args[Array.IndexOf(args.ToArray(), "-o") + 1];
                File.WriteAllText(outputPath,
                    """{"profiles":[{"name":"Checkov","controls":[{"tags":{"checkov_id":"CKV_AWS_20"}},{"tags":{"checkov_id":"CKV_AWS_21"}}]}]}""");
                return Task.FromResult(new ProcessOutcome(0, string.Empty, string.Empty, false));
            });

    private static Configuration BaseConfiguration() => new()
    {
        Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org" },
        Infrastructure = new Infrastructure { Scope = "www.example.org" },
    };

    private static ToolReadiness Ready(string name, string? version = null) =>
        new() { Name = name, Status = ToolStatus.Ready, Version = version, CheckedAt = DateTimeOffset.UtcNow };

    private void ArrangeHealthy()
    {
        _verifier.VerifyAsync(Arg.Any<Configuration>(), Arg.Any<IProgress<ToolReadiness>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult<IReadOnlyList<ToolReadiness>>(ToolCatalogue.All.Select(e =>
                e.Role switch
                {
                    ToolRole.Bundled => Ready(e.Name, e.ExpectedVersion),
                    ToolRole.ImportOnly => new ToolReadiness { Name = e.Name, Status = ToolStatus.Suggested, CheckedAt = DateTimeOffset.UtcNow },
                    _ => new ToolReadiness { Name = e.Name, Status = ToolStatus.Optional, CheckedAt = DateTimeOffset.UtcNow },
                }).ToArray()));
        _runner.ExecuteAsync(Arg.Any<ToolConfiguration>(), Arg.Any<IProgress<ToolExecution>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new ToolExecution
            {
                ToolName = call.Arg<ToolConfiguration>().Name,
                Status = ExecutionStatus.Completed,
                Output = "{}",
                EvidenceReference = $"run-1/{call.Arg<ToolConfiguration>().Name}.bin",
            }));
        _store.SaveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult($"stored/{call.ArgAt<string>(1)}.bin"));
    }

    [Fact]
    public async Task AllSelectedPathsEvidencedPassesTheGate()
    {
        ArrangeHealthy();
        ArrangeSafSuccess();
        var report = await NewSelfTest().RunAsync(BaseConfiguration(), "candidate-test");
        report.Passed.ShouldBeTrue(string.Join("; ", report.Entries.Where(e => !e.EvidencePresent).Select(e => e.Detail)));
        report.Entries.Count.ShouldBe(ToolCatalogue.All.Count);
    }

    [Fact]
    public async Task ZeroSelectionsFailsTheGate()
    {
        ArrangeHealthy();
        var configuration = BaseConfiguration();
        foreach (var entry in ToolCatalogue.All.Where(e => e.Role is ToolRole.Bundled or ToolRole.ImportOnly))
        {
            configuration.ToolConfigurations[entry.Name] = new ToolConfiguration { Name = entry.Name, IsEnabled = false };
        }

        var report = await NewSelfTest().RunAsync(configuration, "candidate-test");
        report.Passed.ShouldBeFalse();
    }

    [Fact]
    public async Task ADisabledSelectedToolFailsTheGate()
    {
        ArrangeHealthy();
        ArrangeSafSuccess();
        var configuration = BaseConfiguration();
        configuration.ToolConfigurations["trivy"] = new ToolConfiguration { Name = "trivy", IsEnabled = false };
        var report = await NewSelfTest().RunAsync(configuration, "candidate-test");
        report.Passed.ShouldBeFalse();
        report.Entries.Single(e => e.ToolName == "trivy").EvidencePresent.ShouldBeFalse();
    }

    [Fact]
    public async Task AStaleVersionFailsTheGate()
    {
        ArrangeHealthy();
        ArrangeSafSuccess();
        _verifier.VerifyAsync(Arg.Any<Configuration>(), Arg.Any<IProgress<ToolReadiness>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult<IReadOnlyList<ToolReadiness>>(ToolCatalogue.All.Select(e =>
                e.Name == "trivy" ? Ready("trivy", "0.70.0")
                : e.Role == ToolRole.Bundled ? Ready(e.Name, e.ExpectedVersion)
                : new ToolReadiness { Name = e.Name, Status = ToolStatus.Suggested, CheckedAt = DateTimeOffset.UtcNow }).ToArray()));
        var report = await NewSelfTest().RunAsync(BaseConfiguration(), "candidate-test");
        report.Passed.ShouldBeFalse();
        report.Entries.Single(e => e.ToolName == "trivy").EvidencePresent.ShouldBeFalse();
    }

    [Fact]
    public async Task AFailedConversionFailsTheGate()
    {
        ArrangeHealthy();
        ArrangeSafSuccess();
        // Poison the trivy conversion fixture so its adapter must fail.
        var poisoned = Directory.CreateTempSubdirectory("trex-selftest-").FullName;
        Directory.CreateDirectory(Path.Combine(poisoned, "conversion"));
        File.WriteAllText(Path.Combine(poisoned, "conversion", "trivy.json"), "{ broken");
        var selfTest = NewSelfTest(poisoned);
        var report = await selfTest.RunAsync(BaseConfiguration(), "candidate-test");
        report.Passed.ShouldBeFalse();
        report.Entries.Single(e => e.ToolName == "trivy").EvidencePresent.ShouldBeFalse();
    }
}
