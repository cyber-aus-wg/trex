using CyberAus.Trex;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>Live probe against tools installed on this machine (T005). Skipped where a tool is absent.</summary>
public sealed class SystemProbeTests
{
    [Theory]
    [InlineData("trivy", "0.77.0")]
    [InlineData("syft", "1.58.0")]
    [InlineData("gitleaks", "8.30.1")]
    [InlineData("goss", "0.4.10")]
    public async Task InstalledToolReportsPinnedVersion(string executable, string expected)
    {
        var probe = new SystemExecutableProbe();
        if (!probe.Exists(executable))
        {
            return; // Tool not installed on this machine; the packaged image test covers it.
        }

        var result = await probe.ProbeVersionAsync(executable, ["--version"]);
        result.Succeeded.ShouldBeTrue();
        result.Output.ShouldContain(expected);
    }

    [Fact]
    public void AbsentExecutableIsNotFound() => new SystemExecutableProbe().Exists("trex-no-such-tool-201").ShouldBeFalse();
}
