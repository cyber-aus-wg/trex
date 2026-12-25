using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Cli.Tests;

internal static class Settings
{
    public const string Valid = """
        {
          "organisation": { "name": "Example Org", "businessEmail": "admin@example.org", "website": "example.org" },
          "infrastructure": { "services": [], "scope": "www.example.org", "exclusions": [] },
          "toolConfigurations": {}
        }
        """;

    public const string Invalid = """
        { "organisation": { "name": "Private Name", "businessEmail": "not-an-email" }, "infrastructure": { "scope": "" } }
        """;
}

public abstract class TemporaryDirectory : IDisposable
{
    protected string Root { get; } = Directory.CreateTempSubdirectory("trex-cli-").FullName;
    protected string Store => Path.Combine(Root, "trex.config.json");

    protected string Write(string name, string contents)
    {
        var path = Path.Combine(Root, name);
        File.WriteAllText(path, contents);
        return path;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}

/// <summary>200-R03: binding, dispatch counts, cancellation and diagnostics with service doubles (T013, T014).</summary>
public sealed class CliDispatchTests : TemporaryDirectory
{
    private readonly IAssessmentCoordinator _coordinator = Substitute.For<IAssessmentCoordinator>();
    private readonly IToolchainVerifier _verifier = Substitute.For<IToolchainVerifier>();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    private Task<int> Run(Action<IServiceCollection>? more, CancellationToken token, params string[] args) =>
        CliApplication.RunAsync([.. args, "--config", Store], _output, _error, services =>
        {
            services.AddSingleton(_coordinator);
            services.AddSingleton(_verifier);
            more?.Invoke(services);
        }, token);

    private Task<int> Run(params string[] args) => Run(null, default, args);

    private async Task SaveValid() =>
        (await Run("config", "save", "--from", Write("in.json", Settings.Valid))).ShouldBe(ExitCode.Success);

    [Fact]
    public async Task AssessRun_DispatchesOnceWithTheSavedSettings()
    {
        await SaveValid();
        _coordinator.RunAsync(default!).ReturnsForAnyArgs(new AssessmentProgress { Status = AssessmentStatus.Completed });

        (await Run("assess", "run", "--acknowledge-authorisation")).ShouldBe(ExitCode.Success);

        await _coordinator.Received(1).RunAsync(
            Arg.Is<Configuration>(c => c.Organisation.Name == "Example Org"),
            Arg.Any<IProgress<AssessmentProgress>?>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(AssessmentStatus.Failed, ExitCode.Failure)]
    [InlineData(AssessmentStatus.Cancelled, ExitCode.Cancelled)]
    public async Task AssessRun_DoesNotReportSuccessForAnUnfinishedRun(AssessmentStatus status, int expected)
    {
        await SaveValid();
        _coordinator.RunAsync(default!).ReturnsForAnyArgs(new AssessmentProgress { Status = status });

        (await Run("assess", "run", "--acknowledge-authorisation")).ShouldBe(expected);
    }

    [Fact]
    public async Task ToolchainVerify_DispatchesOnce_AndFailsWhenAToolIsNotReady()
    {
        await SaveValid();
        _verifier.VerifyAsync(default!).ReturnsForAnyArgs(
            new[] { new ToolReadiness { Name = "scanner", Status = ToolStatus.MissingDependency } });

        (await Run("toolchain", "verify")).ShouldBe(ExitCode.Failure);

        await _verifier.ReceivedWithAnyArgs(1).VerifyAsync(default!);
        _output.ToString().ShouldContain("scanner: MissingDependency");
    }

    [Fact]
    public async Task AssessRun_NeedsTheAuthorisationAcknowledgement()
    {
        await SaveValid();

        (await Run("assess", "run")).ShouldBe(ExitCode.Failure);

        _coordinator.ReceivedCalls().ShouldBeEmpty();
        _error.ToString().ShouldContain("--acknowledge-authorisation");
    }

    [Fact]
    public async Task InvalidStoredSettings_ReachNoService()
    {
        Write("trex.config.json", $$"""{ "schemaVersion": 1, "configuration": {{Settings.Invalid}} }""");

        (await Run("assess", "run", "--acknowledge-authorisation")).ShouldBe(ExitCode.Failure);

        _coordinator.ReceivedCalls().ShouldBeEmpty();
        _error.ToString().ShouldContain("Organisation.BusinessEmail");
        _error.ToString().ShouldNotContain("Private Name");
    }

    [Fact]
    public async Task DeniedCaller_ReachesNoService()
    {
        await SaveValid();
        var access = Substitute.For<IAccessPolicy>();
        access.IsAllowed(default!).ReturnsForAnyArgs(false);

        var code = await Run(s => s.Replace(ServiceDescriptor.Singleton(access)), default, "toolchain", "verify");

        code.ShouldBe(ExitCode.Denied);
        _verifier.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancellation_ReachesTheService()
    {
        await SaveValid();
        using var cancellation = new CancellationTokenSource();
        _coordinator.RunAsync(default!).ReturnsForAnyArgs(async call =>
        {
            cancellation.Cancel();
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return new AssessmentProgress();
        });

        var code = await Run(null, cancellation.Token, "assess", "run", "--acknowledge-authorisation");

        code.ShouldBe(ExitCode.Cancelled);
    }

    [Fact]
    public async Task AssessRunRequiresAuthorisationAndThenRuns()
    {
        await SaveValid();

        var denied = await CliApplication.RunAsync(["assess", "run", "--config", Store], _output, _error);
        denied.ShouldBe(ExitCode.Failure, "missing authorisation acknowledgement must not start a run");

        var code = await CliApplication.RunAsync(
            ["assess", "run", "--acknowledge-authorisation", "--config", Store], _output, _error);

        // 202 registered a real coordinator; with no evidence wired it reports limitations,
        // which is a failed run (exit 1), never "unavailable" (exit 3).
        code.ShouldBe(ExitCode.Failure);
        _output.ToString().ShouldContain("Assessment");
        _error.ToString().ShouldNotContain("not available");
    }

    [Fact]
    public async Task ToolchainSelfTestReportsPerEntryEvidenceWithoutSavedConfig()
    {
        var code = await Run("toolchain", "self-test");

        // 0 on a fully equipped host, 1 where a bundled tool is absent; never a crash or usage error.
        code.ShouldBeInRange(ExitCode.Success, ExitCode.Failure);
        _output.ToString().ShouldContain("trivy:");
        _output.ToString().ShouldContain("Self-test");
    }

    [Fact]
    public async Task ToolchainVerifyRunsTheRealVerifier()
    {
        await SaveValid();

        var code = await CliApplication.RunAsync(["toolchain", "verify", "--config", Store], _output, _error);

        // 0 when every entry is ready or merely unavailable-by-choice, 1 when a bundled tool is
        // missing or misconfigured on this machine; never 3: 201 registered an implementation.
        code.ShouldBeInRange(ExitCode.Success, ExitCode.Failure);
        _output.ToString().ShouldContain("trivy:");
        _output.ToString().ShouldContain("checked ");
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("config", "explode")]
    [InlineData("config", "save")]
    [InlineData("config", "show", "--bogus")]
    [InlineData("config", "show", "--output", "xml")]
    public async Task UnsupportedInput_IsAUsageError(params string[] args)
    {
        (await Run(args)).ShouldBe(ExitCode.Usage);

        _error.ToString().ShouldNotBeEmpty();
        _coordinator.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task BadOptions_AreDiagnosed()
    {
        var code = await CliApplication.RunAsync(["config", "show", "--config", " "], _output, _error);

        code.ShouldBe(ExitCode.Failure);
        _error.ToString().ShouldContain("configuration path");
    }

    [Fact]
    public async Task BrokenRegistration_IsDiagnosed()
    {
        var code = await Run(s => s.RemoveAll<IConfigurationProvider>(), default, "config", "show");

        code.ShouldBe(ExitCode.Failure);
        _error.ToString().ShouldContain("could not start");
    }
}

/// <summary>200-R03: the compiled CLI with the real file provider (T015, T016).</summary>
public sealed class CliProcessTests : TemporaryDirectory
{
    private async Task<(int Code, string Output, string Error)> Trex(params string[] args)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Root,
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Trex.Cli.dll"));
        foreach (var argument in args)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await process.WaitForExitAsync(timeout.Token);
        return (process.ExitCode, await output, await error);
    }

    private static int Count(string text, string value) => text.Split(value).Length - 1;

    [Fact]
    public async Task ValidSettings_SurviveARestart_WithOneDispatch()
    {
        var saved = await Trex("config", "save", "--from", Write("in.json", Settings.Valid));

        saved.Code.ShouldBe(ExitCode.Success, saved.Error);
        Count(saved.Error, "Operation config.save Succeeded").ShouldBe(1);

        var shown = await Trex("config", "show", "--output", "json");

        shown.Code.ShouldBe(ExitCode.Success, shown.Error);
        // Standard output is the document alone; logs go to standard error.
        using var document = JsonDocument.Parse(shown.Output);
        document.RootElement.GetProperty("organisation"u8).GetProperty("name"u8).GetString().ShouldBe("Example Org");
        shown.Error.ShouldNotContain("admin@example.org");
    }

    [Fact]
    public async Task RejectedRequest_ChangesNothing_AndDiagnosesWithoutValues()
    {
        (await Trex("config", "save", "--from", Write("in.json", Settings.Valid))).Code.ShouldBe(ExitCode.Success);
        var before = File.ReadAllText(Store);

        var rejected = await Trex("config", "save", "--from", Write("bad.json", Settings.Invalid));

        rejected.Code.ShouldBe(ExitCode.Failure);
        rejected.Error.ShouldContain("Organisation.BusinessEmail");
        rejected.Error.ShouldNotContain("Private Name");
        rejected.Error.ShouldNotContain("not-an-email");
        File.ReadAllText(Store).ShouldBe(before);
    }

    [Theory]
    [InlineData("{ Private Name")]
    [InlineData("""{ "organisaton": {} }""")]
    [InlineData("null")]
    public async Task MalformedInput_IsRejected(string contents)
    {
        var result = await Trex("config", "validate", "--from", Write("bad.json", contents));

        result.Code.ShouldBe(ExitCode.Failure);
        result.Error.ShouldNotContain("Private Name");
    }

    [Fact]
    public async Task UnsupportedCommand_ExitsWithUsage()
    {
        var result = await Trex("nonsense");

        result.Code.ShouldBe(ExitCode.Usage);
        result.Error.ShouldContain("Usage");
        File.Exists(Store).ShouldBeFalse();
    }
}
