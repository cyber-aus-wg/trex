using System.Text;
using CyberAus.Trex;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R02 · T05/T06: Validate → Prepare → Execute → Collect ordering, cancellation,
/// partial output and cross-run isolation at the real process boundary's contract.</summary>
public sealed class ToolRunnerTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private readonly IProcessRunner _runner = Substitute.For<IProcessRunner>();
    private readonly IEvidenceStore _store = Substitute.For<IEvidenceStore>();
    private readonly string _root = Directory.CreateTempSubdirectory("trex-evidence-").FullName;

    private ToolRunner NewRunner() => new(_runner, _store, () => Start, NullLogger<ToolRunner>.Instance);

    private static ToolConfiguration Tool(string name, Dictionary<string, string>? settings = null) =>
        new() { Name = name, Settings = settings ?? new() };

    [Fact]
    public async Task InvalidConfigurationFailsBeforeDispatch()
    {
        var execution = await NewRunner().ExecuteAsync(Tool("trivy", new() { ["apiToken"] = "leaked" }));
        execution.Status.ShouldBe(ExecutionStatus.Failed);
        execution.Errors.ShouldNotBeEmpty();
        _runner.ReceivedCalls().ShouldBeEmpty();
        _store.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task UnknownToolFailsWithoutDispatch()
    {
        var execution = await NewRunner().ExecuteAsync(Tool("no-such-tool"));
        execution.Status.ShouldBe(ExecutionStatus.Failed);
        _runner.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task SuccessfulRunCollectsOutputOnceWithTiming()
    {
        _runner.RunAsync("trivy", Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessOutcome(0, "{\"ok\":true}", string.Empty, false));
        _store.SaveAsync(Arg.Any<string>(), "trivy", Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns("run-1/trivy-abc.json");

        var execution = await NewRunner().ExecuteAsync(Tool("trivy"));

        execution.Status.ShouldBe(ExecutionStatus.Completed);
        execution.Output.ShouldBe("{\"ok\":true}");
        execution.EvidenceReference.ShouldBe("run-1/trivy-abc.json");
        execution.StartedAt.ShouldBe(Start);
        execution.EndedAt.ShouldBe(Start);
        _runner.Received(1).RunAsync("trivy", Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        _store.Received(1).SaveAsync(Arg.Any<string>(), "trivy", Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NonZeroExitIsFailedButOutputIsRetained()
    {
        _runner.RunAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessOutcome(2, "partial output", "boom", false));
        _store.SaveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns("run-2/trivy-def.json");

        var execution = await NewRunner().ExecuteAsync(Tool("trivy"));

        execution.Status.ShouldBe(ExecutionStatus.Failed);
        execution.Output.ShouldBe("partial output");
        execution.EvidenceReference.ShouldBe("run-2/trivy-def.json");
        execution.Errors.ShouldNotBeEmpty();
        execution.Errors.ShouldNotContain(e => e.Contains("boom"), "raw tool stderr must not leak into diagnostics");
    }

    [Fact]
    public async Task CancelledRunIsMarkedCancelledAndKeepsPartialOutput()
    {
        _runner.RunAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessOutcome(null, "half way", string.Empty, true));

        var execution = await NewRunner().ExecuteAsync(Tool("trivy"));

        execution.Status.ShouldBe(ExecutionStatus.Cancelled);
        execution.Output.ShouldBe("half way");
    }

    [Fact]
    public async Task CancellationBeforeStartDoesNotDispatch()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var execution = await NewRunner().ExecuteAsync(Tool("trivy"), cancellationToken: cts.Token);
        execution.Status.ShouldBe(ExecutionStatus.Cancelled);
        _runner.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunsAreIsolatedWithDistinctEvidence()
    {
        var counter = 0;
        _runner.RunAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessOutcome(0, "{}", string.Empty, false));
        _store.SaveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(_ => $"run-{++counter}/trivy-x.json");

        var first = await NewRunner().ExecuteAsync(Tool("trivy"));
        var second = await NewRunner().ExecuteAsync(Tool("trivy"));

        first.EvidenceReference.ShouldNotBe(second.EvidenceReference);
    }

    [Fact]
    public async Task FileEvidenceStoreRoundTripsAndRejectsTraversal()
    {
        var store = new FileEvidenceStore(_root);
        var reference = await store.SaveAsync("run-1", "trivy", new MemoryStream(Encoding.UTF8.GetBytes("native")));
        using (var opened = await store.OpenAsync(reference))
        {
            using var reader = new StreamReader(opened);
            (await reader.ReadToEndAsync()).ShouldBe("native");
        }

        await Should.ThrowAsync<ArgumentException>(() => store.OpenAsync("../outside.json"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
