using CyberAus.Trex;
using CyberAus.Trex.Toolchain;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R01 · T04: readiness distinguishes missing binary, missing dependency, disabled,
/// configuration needed, incompatible version, healthy and failed probes.</summary>
public sealed class ReadinessTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly IExecutableProbe _probe = Substitute.For<IExecutableProbe>();

    private ToolchainVerifier Verifier(IReadOnlyList<ToolCatalogueEntry>? catalogue = null) =>
        new(_probe, () => Now, catalogue ?? ToolCatalogue.All);

    private static ToolCatalogueEntry Entry(string name, string executable, string expected, string[]? dependencies = null,
        string[]? requiredSettings = null) =>
        new(name, "Test", ToolRole.Bundled, executable, ["--version"], expected,
            requiredSettings ?? Array.Empty<string>(), Array.Empty<string>(),
            dependencies ?? Array.Empty<string>(), "https://example.org", "MIT", "Bundled");

    private static Configuration WithTool(string name, ToolConfiguration? tool) =>
        new()
        {
            Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org" },
            Infrastructure = new Infrastructure { Scope = "www.example.org" },
            ToolConfigurations = tool is null ? new() : new() { [name] = tool },
        };

    [Fact]
    public async Task MissingBinaryIsMissingDependency()
    {
        _probe.Exists("trivy").Returns(false);
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy", null));
        result.Count.ShouldBe(1);
        result.Single().Name.ShouldBe("trivy");
        result.Single().Status.ShouldBe(ToolStatus.MissingDependency);
        result.Single().Version.ShouldBeNull();
        result.Single().Message.ShouldContain("trivy");
        result.Single().CheckedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task MissingDependencyIsMissingDependency()
    {
        _probe.Exists("naabu").Returns(true);
        _probe.Exists("libpcap").Returns(false);
        var result = await Verifier([Entry("naabu", "naabu", "2.8.0", ["libpcap"])]).VerifyAsync(WithTool("naabu", null));
        result.Single().Status.ShouldBe(ToolStatus.MissingDependency);
        result.Single().Message.ShouldContain("libpcap");
    }

    [Fact]
    public async Task DisabledEntryIsDisabledWithoutProbing()
    {
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")])
            .VerifyAsync(WithTool("trivy", new ToolConfiguration { Name = "trivy", IsEnabled = false }));
        result.Single().Status.ShouldBe(ToolStatus.Disabled);
        _probe.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task MissingRequiredSettingIsMisconfigured()
    {
        _probe.Exists("conftest").Returns(true);
        var result = await Verifier([Entry("conftest", "conftest", "0.71.1", requiredSettings: ["policyPath"])])
            .VerifyAsync(WithTool("conftest", new ToolConfiguration { Name = "conftest" }));
        result.Single().Status.ShouldBe(ToolStatus.Misconfigured);
        result.Single().Message.ShouldContain("policyPath");
    }

    [Fact]
    public async Task IncompatibleVersionIsMisconfigured()
    {
        _probe.Exists("trivy").Returns(true);
        _probe.ProbeVersionAsync("trivy", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(new VersionProbeResult(true, "Version: 0.70.0"));
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy", null));
        result.Single().Status.ShouldBe(ToolStatus.Misconfigured);
        result.Single().Version.ShouldBe("0.70.0");
        result.Single().Message.ShouldContain("0.77.0");
    }

    [Fact]
    public async Task HealthyEntryIsReadyWithVersion()
    {
        _probe.Exists("trivy").Returns(true);
        _probe.ProbeVersionAsync("trivy", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(new VersionProbeResult(true, "Version: 0.77.0\nVulnerability DB: 2"));
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy", null));
        var readiness = result.Single();
        readiness.Status.ShouldBe(ToolStatus.Ready);
        readiness.Version.ShouldBe("0.77.0");
        readiness.CheckedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task FailedVersionProbeIsUnknown()
    {
        _probe.Exists("trivy").Returns(true);
        _probe.ProbeVersionAsync("trivy", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(new VersionProbeResult(false, string.Empty));
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy", null));
        result.Single().Status.ShouldBe(ToolStatus.Unknown);
    }

    [Fact]
    public async Task InvalidConfigurationIsMisconfiguredBeforeProbing()
    {
        var result = await Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy",
            new ToolConfiguration { Name = "trivy", Settings = new() { ["apiToken"] = "leaked" } }));
        result.Single().Status.ShouldBe(ToolStatus.Misconfigured);
        _probe.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ImportOnlyEnabledEntryIsSuggested()
    {
        var entry = new ToolCatalogueEntry("nmap", "Inventory", ToolRole.ImportOnly, null, null, null,
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
            "https://nmap.org", "BSD", "Import-only");
        var result = await Verifier([entry]).VerifyAsync(WithTool("nmap", null));
        result.Single().Status.ShouldBe(ToolStatus.Suggested);
    }

    [Fact]
    public async Task ProgressIsReportedForEachEntry()
    {
        var entries = new[] { Entry("trivy", "trivy", "0.77.0"), Entry("syft", "syft", "1.58.0") };
        _probe.Exists(Arg.Any<string>()).Returns(false);
        var seen = new List<string>();
        var progress = new SynchronousProgress<ToolReadiness>(r => seen.Add(r.Name));
        await Verifier(entries).VerifyAsync(WithTool("trivy", null), progress);
        seen.ShouldBe(new[] { "trivy", "syft" });
    }

    [Fact]
    public async Task CancellationIsHonoured()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Should.ThrowAsync<OperationCanceledException>(
            () => Verifier([Entry("trivy", "trivy", "0.77.0")]).VerifyAsync(WithTool("trivy", null), cancellationToken: cts.Token));
    }

    private sealed class SynchronousProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

}
