using System.Text;
using CyberAus.Trex;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R02 · T06: real process boundary + real evidence store. Mixed contributors keep
/// their own evidence; a failure or cancellation never erases a completed result.</summary>
public sealed class RunnerIntegrationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-run-").FullName;

    private ToolRunner NewRunner() => new(new SystemProcessRunner(), new FileEvidenceStore(_root),
        () => DateTimeOffset.UtcNow, NullLogger<ToolRunner>.Instance,
        new[] { new ToolCatalogueEntry("fixture-tool", "Test", ToolRole.Bundled, "python3", ["--version"], null,
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), "https://example.org", "MIT", "Test") });

    private static ToolConfiguration FixtureTool(string argumentsJson) =>
        new() { Name = "fixture-tool", Settings = new() { ["arguments"] = argumentsJson } };

    [Fact]
    public async Task SuccessfulAndFailedRunsKeepSeparateEvidence()
    {
        var ok = await NewRunner().ExecuteAsync(FixtureTool("[\"-c\", \"import sys; print('{\\\"ok\\\":true}'); sys.exit(0)\"]"));
        var bad = await NewRunner().ExecuteAsync(FixtureTool("[\"-c\", \"import sys; print('partial'); sys.exit(2)\"]"));

        ok.Status.ShouldBe(ExecutionStatus.Completed);
        bad.Status.ShouldBe(ExecutionStatus.Failed);
        ok.EvidenceReference.ShouldNotBe(bad.EvidenceReference);

        var store = new FileEvidenceStore(_root);
        using var okStream = await store.OpenAsync(ok.EvidenceReference!);
        (await new StreamReader(okStream).ReadToEndAsync()).ShouldContain("ok");
        using var badStream = await store.OpenAsync(bad.EvidenceReference!);
        (await new StreamReader(badStream).ReadToEndAsync()).ShouldBe("partial\n");
    }

    [Fact]
    public async Task CancelledRunDoesNotTouchEarlierEvidence()
    {
        var ok = await NewRunner().ExecuteAsync(FixtureTool("[\"-c\", \"print('kept')\"]"));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var cancelled = await NewRunner().ExecuteAsync(FixtureTool("[\"-c\", \"print('never')\"]"), cancellationToken: cts.Token);

        cancelled.Status.ShouldBe(ExecutionStatus.Cancelled);
        using var stream = await new FileEvidenceStore(_root).OpenAsync(ok.EvidenceReference!);
        (await new StreamReader(stream).ReadToEndAsync()).ShouldBe("kept\n");
    }

    [Fact]
    public async Task RealGitleaksFailureStillRetainsOutput()
    {
        if (!new SystemExecutableProbe().Exists("gitleaks"))
        {
            return; // Covered by the packaged image check where gitleaks is always present.
        }

        var dir = Directory.CreateTempSubdirectory("trex-gitleaks-").FullName;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(dir, "token.txt"),
                "github_token = \"ghp_Q7zX9kLm2pQrStUvWxYzAbCdEfGhIjKlMn\"\n");
            var runner = new ToolRunner(new SystemProcessRunner(), new FileEvidenceStore(_root),
                () => DateTimeOffset.UtcNow, NullLogger<ToolRunner>.Instance,
                new[] { new ToolCatalogueEntry("gitleaks", "Test", ToolRole.Bundled, "gitleaks", ["--version"], null,
                    Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), "https://example.org", "MIT", "Test") });
            var execution = await runner.ExecuteAsync(new ToolConfiguration
            {
                Name = "gitleaks",
                Settings = new() { ["arguments"] = "[\"detect\", \"--no-git\", \"--no-banner\", \"--source\", \"" + dir + "\"]" },
            });

            execution.Status.ShouldBe(ExecutionStatus.Failed, "gitleaks exits 1 when it finds a secret");
            execution.Output.ShouldNotBeEmpty();
            execution.EvidenceReference.ShouldNotBeNull();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
