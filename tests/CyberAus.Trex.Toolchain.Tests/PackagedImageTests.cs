using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R01 · T04/T06: the packaged image is built from published output and runtime assets
/// only. These checks run against the repository sources; the live container checks run in
/// scripts/test-packaged.sh against the built image.</summary>
public sealed class PackagedImageTests
{
    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Trex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static string Dockerfile => File.ReadAllText(Path.Combine(RepoRoot(), "Dockerfile"));
    private static string DockerIgnore => File.ReadAllText(Path.Combine(RepoRoot(), ".dockerignore"));

    [Fact]
    public void ImagePublishesFromTheSdkStageThenRunsOnRuntimeOnly()
    {
        Dockerfile.ShouldContain("dotnet publish");
        Dockerfile.ShouldContain("mcr.microsoft.com/dotnet/runtime");
        // The final stage must not be the SDK image.
        var stages = Dockerfile.Split('\n').Where(l => l.TrimStart().StartsWith("FROM", StringComparison.OrdinalIgnoreCase)).ToArray();
        stages.Length.ShouldBeGreaterThan(1);
        stages[^1].ShouldContain("runtime");
        stages[^1].ShouldNotContain("sdk");
    }

    [Fact]
    public void BuildContextExcludesSourcesSecretsAndBuildOutputs()
    {
        foreach (var entry in new[] { ".git", "bin/", "obj/", ".venv/", "*.private.md", "private/", "trex.config.json", ".env*" })
        {
            DockerIgnore.ShouldContain(entry);
        }

        DockerIgnore.ShouldContain("tests/", customMessage: "only the packaged fixtures are copied, not the test sources");
    }

    [Fact]
    public void ImageDefinesAHealthCheckAndEntrypoint()
    {
        Dockerfile.ShouldContain("HEALTHCHECK");
        Dockerfile.ShouldContain("ENTRYPOINT");
        Dockerfile.ShouldContain("Trex.Cli");
    }

    [Fact]
    public void BundledToolsArePinnedAndChecksumVerified()
    {
        foreach (var tool in new[] { "trivy", "syft", "naabu", "conftest", "osv-scanner", "gitleaks", "goss" })
        {
            Dockerfile.ShouldContain(tool, Case.Insensitive);
        }

        Dockerfile.ShouldContain("sha256sum", customMessage: "downloads are verified before install");
    }
}
