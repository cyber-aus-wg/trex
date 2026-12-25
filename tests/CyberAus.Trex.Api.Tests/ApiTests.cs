using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using System.Security.Claims;
using System.Text.Json;
using CyberAus.Trex;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Xunit.Abstractions;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Api.Tests;

/// <summary>204-R01 · T15: API operations bind, validate, authorise and call the shared
/// services exactly once. No internal details or credentials escape in responses.</summary>
public sealed class ApiTests(ITestOutputHelper output) : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-api-").FullName;
    private readonly ITestOutputHelper _output = output;

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Trex:ConfigPath", Path.Combine(_root, "trex.config.json"));
        builder.UseSetting("Trex:RunStoreRoot", Path.Combine(_root, "runs"));
        builder.UseSetting("Trex:DocumentStoreRoot", Path.Combine(_root, "documents"));
        builder.UseSetting("Trex:EvidenceRoot", Path.Combine(_root, "evidence"));
    });

    private HttpClient Client() => Factory().CreateClient();

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private static string ValidConfigurationJson => """
        {
          "organisation": { "name": "Example Org", "businessEmail": "admin@example.org", "website": "example.org" },
          "infrastructure": { "services": [], "scope": "www.example.org", "exclusions": [] },
          "toolConfigurations": {}
        }
        """;

    [Fact]
    public async Task HealthReportsOk()
    {
        var response = await Client().GetAsync("/api/health");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SavingValidConfigurationReachesTheSharedService()
    {
        var response = await Client().PutAsJsonAsync("/api/config", JsonDocument.Parse(ValidConfigurationJson));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var loaded = await Client().GetAsync("/api/config");
        (await loaded.Content.ReadAsStringAsync()).ShouldContain("Example Org");
    }

    [Fact]
    public async Task InvalidConfigurationIsRejectedBeforeStorage()
    {
        var response = await Client().PutAsJsonAsync("/api/config",
            JsonDocument.Parse("""{ "organisation": { "name": "x", "businessEmail": "not-an-email" }, "infrastructure": { "scope": "" } }"""));
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Client().GetAsync("/api/config")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StartingAnAssessmentRequiresAcknowledgement()
    {
        await Client().PutAsJsonAsync("/api/config", JsonDocument.Parse(ValidConfigurationJson));
        var unacknowledged = await Client().PostAsJsonAsync("/api/assessments", new { authorisationAcknowledged = false });
        unacknowledged.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var started = await Client().PostAsJsonAsync("/api/assessments", new { authorisationAcknowledged = true });
        started.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var body = await started.Content.ReadAsStringAsync();
        body.ShouldContain("assessmentId");
    }

    [Fact]
    public async Task UnknownRunIsNotFound()
    {
        (await Client().GetAsync("/api/assessments/00000000-0000-0000-0000-000000000000")).StatusCode
            .ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ToolVerificationReturnsReadiness()
    {
        await Client().PutAsJsonAsync("/api/config", JsonDocument.Parse(ValidConfigurationJson));
        var response = await Client().GetAsync("/api/tools");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain("trivy");
    }

    [Fact]
    public async Task DeniedClaimNeverReachesTheService()
    {
        var provider = Substitute.For<IConfigurationProvider>();
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Trex:ConfigPath", Path.Combine(_root, "denied.json"));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IConfigurationProvider>();
                services.AddSingleton(provider);
                services.AddSingleton<IAccessPolicy>(new ClaimsAccessPolicy(
                    new AccessOptions { RequiredClaimType = "role", RequiredClaimValue = "assessor" }));
            });
        });
        var response = await factory.CreateClient().GetAsync("/api/config");
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await provider.DidNotReceive().LoadAsync(Arg.Any<CancellationToken>());
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
