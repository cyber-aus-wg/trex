using System.Security.Claims;
using System.Text.Json;
using CyberAus.Trex.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Tests;

/// <summary>Builds a fresh valid configuration for each test.</summary>
internal static class Sample
{
    public static Configuration Valid(string name = "Example Org") => new()
    {
        Organisation = new Organisation { Name = name, BusinessEmail = "admin@example.org", Website = "example.org" },
        Infrastructure = new Infrastructure
        {
            Services = { new ServiceConfiguration { Id = "web", Name = "Website" } },
            Scope = "www.example.org",
            Exclusions = { "staging.example.org" },
        },
        ToolConfigurations =
        {
            ["scanner"] = new ToolConfiguration
            {
                Name = "scanner",
                Settings = { ["region"] = "au" },
                SecretReferences = { ["apiToken"] = "env:SCANNER_TOKEN" },
            },
        },
    };
}

/// <summary>200-R02: configuration contracts (T008, T009).</summary>
public class ConfigurationModelTests
{
    [Fact]
    public void Sample_IsValid() => Sample.Valid().Validate().ShouldBeEmpty();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Website_MayBeAbsent(string? website)
    {
        var configuration = Sample.Valid();
        configuration.Organisation.Website = website;

        configuration.IsValid.ShouldBeTrue();
        configuration.Organisation.WebsiteDomain.ShouldBeNull();
    }

    [Theory]
    [InlineData("example.org")]
    [InlineData("https://Example.org/about")]
    [InlineData("http://example.org:8080")]
    public void Website_AcceptsOptionalScheme(string website) =>
        new Organisation { Website = website }.WebsiteDomain.ShouldBe("example.org");

    [Fact]
    public void Website_SuggestionComesFromEmail_AndCorrectionWins()
    {
        var organisation = new Organisation { BusinessEmail = "a@Example.org" };
        organisation.SuggestedWebsite.ShouldBe("https://example.org");
        organisation.Website.ShouldBeNull();

        organisation.Website = "other.example.net";
        organisation.WebsiteDomain.ShouldBe("other.example.net");
    }

    public static TheoryData<string, Action<Configuration>> Invalid => new()
    {
        { "Organisation.Name", c => c.Organisation.Name = " " },
        { "Organisation.BusinessEmail", c => c.Organisation.BusinessEmail = "nope" },
        { "Organisation.Website", c => c.Organisation.Website = "not a site" },
        { "Organisation.Website", c => c.Organisation.Website = "ftp://example.org" },
        { "Organisation.Website", c => c.Organisation.Website = "https://user:pw@example.org" },
        { "Infrastructure.Scope", c => c.Infrastructure.Scope = "" },
        { "Infrastructure.Exclusions[0]", c => c.Infrastructure.Exclusions[0] = " " },
        { "Infrastructure.Services[0].Name", c => c.Infrastructure.Services[0].Name = "" },
        { "Infrastructure.Services[1].Id", c => c.Infrastructure.Services.Add(new() { Id = "web", Name = "Again" }) },
        { "Infrastructure.Services[0]", c => c.Infrastructure.Services[0] = null! },
        { "ToolConfigurations[other]", c => c.ToolConfigurations["other"] = new() { Name = "scanner" } },
        { "ToolConfigurations[scanner].Settings[password]", c => c.ToolConfigurations["scanner"].Settings["password"] = "x" },
        { "ToolConfigurations[scanner].SecretReferences[apiToken]", c => c.ToolConfigurations["scanner"].SecretReferences["apiToken"] = "abc123" },
        { "ToolConfigurations[scanner]", c => c.ToolConfigurations["scanner"] = null! },
        { "Organisation", c => c.Organisation = null! },
        { "Infrastructure", c => c.Infrastructure = null! },
    };

    [Theory, MemberData(nameof(Invalid))]
    public void InvalidCombination_IsReportedAtItsPath(string path, Action<Configuration> spoil)
    {
        var configuration = Sample.Valid();
        spoil(configuration);

        configuration.Validate().ShouldContain(e => e.Path == path);
    }

    [Fact]
    public void ToolExecution_RoundTripsThroughJson()
    {
        var execution = new ToolExecution
        {
            ToolName = "scanner",
            Status = ExecutionStatus.Completed,
            StartedAt = DateTimeOffset.UnixEpoch,
            EndedAt = DateTimeOffset.UnixEpoch.AddSeconds(3),
            Output = "done",
        };

        var copy = JsonSerializer.Deserialize<ToolExecution>(JsonSerializer.Serialize(execution))!;

        copy.Elapsed.ShouldBe(TimeSpan.FromSeconds(3));
        copy.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ToolExecution_FailureNeedsADiagnostic()
    {
        var execution = new ToolExecution { ToolName = "scanner", Status = ExecutionStatus.Failed };
        execution.IsValid.ShouldBeFalse();

        execution.Errors.Add("exit code 2");
        execution.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void ToolExecution_ProgressMustBeAPercentage(double progress) =>
        new ToolExecution { ToolName = "scanner", Progress = progress }.IsValid.ShouldBeFalse();

    [Fact]
    public void ToolChain_RejectsUnknownDependenciesAndBadOrder()
    {
        ToolChain Chain() => new()
        {
            Tools = { ["a"] = new() { Name = "a" }, ["b"] = new() { Name = "b" } },
            Dependencies = { ["b"] = new() { "a" } },
            ExecutionOrder = { "a", "b" },
        };

        Chain().IsValid.ShouldBeTrue();

        var unknown = Chain();
        unknown.Dependencies["b"].Add("missing");
        unknown.IsValid.ShouldBeFalse();

        var reversed = Chain();
        reversed.ExecutionOrder.Reverse();
        reversed.IsValid.ShouldBeFalse();
    }
}

/// <summary>200-R02: the shared configuration workflow with substitutes (T010).</summary>
public class ConfigurationServiceTests
{
    private readonly IConfigurationProvider _provider = Substitute.For<IConfigurationProvider>();
    private readonly ClaimsPrincipal _operator = new(new ClaimsIdentity(new[] { new Claim("role", "operator") }, "test"));
    private readonly ClaimsPrincipal _stranger = new(new ClaimsIdentity());

    private ConfigurationService Service(ILogger<ConfigurationService>? logger = null) => new(
        _provider,
        new ClaimsAccessPolicy(new AccessOptions { RequiredClaimType = "role", RequiredClaimValue = "operator" }),
        logger ?? NullLogger<ConfigurationService>.Instance);

    [Fact]
    public async Task ValidSave_WritesOnce()
    {
        var configuration = Sample.Valid();
        using var cancellation = new CancellationTokenSource();

        var result = await Service().SaveAsync(configuration, _operator, cancellation.Token);

        result.Status.ShouldBe(OperationStatus.Succeeded);
        await _provider.Received(1).SaveAsync(configuration, cancellation.Token);
    }

    [Fact]
    public async Task InvalidSave_DoesNotCallTheStore()
    {
        var configuration = Sample.Valid();
        configuration.Infrastructure.Scope = "";

        var result = await Service().SaveAsync(configuration, _operator);

        result.Status.ShouldBe(OperationStatus.Invalid);
        _provider.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task DeniedCaller_NeverReachesTheStore()
    {
        var service = Service();

        (await service.SaveAsync(Sample.Valid(), _stranger)).Status.ShouldBe(OperationStatus.Denied);
        (await service.LoadAsync(_stranger)).Status.ShouldBe(OperationStatus.Denied);
        (await service.DeleteAsync(_stranger)).Status.ShouldBe(OperationStatus.Denied);
        _provider.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task FailedWrite_IsReported()
    {
        _provider.SaveAsync(default!, default).ThrowsAsyncForAnyArgs(new ConfigurationStoreException("disk full"));

        var result = await Service().SaveAsync(Sample.Valid(), _operator);

        result.Status.ShouldBe(OperationStatus.Failed);
        result.Errors.ShouldContain(e => e.Message == "disk full");
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        _provider.SaveAsync(default!, default).ThrowsAsyncForAnyArgs(new OperationCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(() => Service().SaveAsync(Sample.Valid(), _operator));
    }

    [Fact]
    public async Task Load_ReportsMissingAndInvalidStoredSettings()
    {
        (await Service().LoadAsync(_operator)).Status.ShouldBe(OperationStatus.NotFound);

        _provider.LoadAsync(default).ReturnsForAnyArgs(new Configuration());
        var invalid = await Service().LoadAsync(_operator);

        invalid.Status.ShouldBe(OperationStatus.Invalid);
        invalid.Value.ShouldBeNull();
    }

    [Fact]
    public async Task Telemetry_RecordsTheOutcomeWithoutPayloads()
    {
        var logger = new RecordingLogger();

        await Service(logger).SaveAsync(Sample.Valid("Secret Org Name"), _operator);

        var line = logger.Lines.ShouldHaveSingleItem();
        line.ShouldContain("config.save");
        line.ShouldContain("Succeeded");
        line.ShouldNotContain("Secret Org Name");
        line.ShouldNotContain("example.org");
    }

    private sealed class RecordingLogger : ILogger<ConfigurationService>
    {
        public List<string> Lines { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception));
    }
}

/// <summary>200-R02: the real file provider, on an isolated directory (T011, T012).</summary>
public sealed class FileConfigurationProviderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("trex-config-").FullName;
    private string StorePath => Path.Combine(_directory, "nested", "config.json");
    private FileConfigurationProvider Open() => new(StorePath);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task MissingStore_LoadsNothing()
    {
        (await Open().LoadAsync()).ShouldBeNull();
        (await Open().DeleteAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task SavedSettings_SurviveReopen_Replace_AndDelete()
    {
        await Open().SaveAsync(Sample.Valid());

        var reopened = (await Open().LoadAsync())!;
        JsonSerializer.Serialize(reopened).ShouldBe(JsonSerializer.Serialize(Sample.Valid()));

        await Open().SaveAsync(Sample.Valid("Renamed"));
        (await Open().LoadAsync())!.Organisation.Name.ShouldBe("Renamed");

        (await Open().DeleteAsync()).ShouldBeTrue();
        (await Open().LoadAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task InvalidReplacement_KeepsTheLastValidSettings()
    {
        await Open().SaveAsync(Sample.Valid());
        var before = await File.ReadAllTextAsync(StorePath);
        var replacement = Sample.Valid("Broken");
        replacement.Infrastructure.Scope = "";

        await Should.ThrowAsync<ConfigurationStoreException>(() => Open().SaveAsync(replacement));

        (await File.ReadAllTextAsync(StorePath)).ShouldBe(before);
    }

    [Fact]
    public async Task CancelledSave_KeepsTheLastValidSettings()
    {
        await Open().SaveAsync(Sample.Valid());

        await Should.ThrowAsync<OperationCanceledException>(
            () => Open().SaveAsync(Sample.Valid("Cancelled"), new CancellationToken(canceled: true)));

        (await Open().LoadAsync())!.Organisation.Name.ShouldBe("Example Org");
        Directory.GetFiles(Path.GetDirectoryName(StorePath)!).ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("""{"schemaVersion":99,"configuration":{}}""")]
    [InlineData("""{"schemaVersion":1}""")]
    public async Task UnreadableStore_FailsWithoutEchoingContents(string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        await File.WriteAllTextAsync(StorePath, contents);

        var error = await Should.ThrowAsync<ConfigurationStoreException>(() => Open().LoadAsync());

        error.Message.ShouldNotContain("broken");
    }

    [Fact]
    public async Task StoreIsPrivateToItsOwner()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        await Open().SaveAsync(Sample.Valid());

        File.GetUnixFileMode(StorePath).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}
