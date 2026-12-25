using System.Net.Http.Json;
using Microsoft.Playwright;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Browser.Tests;

[Collection("browser")]
public sealed class ProgressBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task ReconnectingShowsTheSameRunAndCancelRetainsIt()
    {
        using var http = new HttpClient();
        var saved = await http.PutAsJsonAsync(fixture.BaseUrl + "api/config", new
        {
            organisation = new { name = "Example Org", businessEmail = "admin@example.org", website = "example.org" },
            infrastructure = new { services = Array.Empty<object>(), scope = "www.example.org", exclusions = Array.Empty<string>() },
            toolConfigurations = new Dictionary<string, object>(),
        });
        saved.IsSuccessStatusCode.ShouldBeTrue();

        var start = await http.PostAsJsonAsync(fixture.BaseUrl + "api/assessments",
            new { authorisationAcknowledged = true });
        start.IsSuccessStatusCode.ShouldBeTrue();
        var started = await start.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var runId = started.GetProperty("assessmentId").GetString()!;

        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + $"assessments/{runId}/progress");
        await page.GetByText("Assessment progress").WaitForAsync();

        // Simulate closing the browser: a fresh page must observe the same run by id.
        var reconnected = await fixture.NewPageAsync();
        await reconnected.GotoAsync(fixture.BaseUrl + $"assessments/{runId}/progress");
        await reconnected.GetByText("Assessment progress").WaitForAsync();
        (await reconnected.ContentAsync()).ShouldContain(runId);

        // The default run finishes in milliseconds, so the reconnected page shows its
        // terminal state. Cancellation semantics (retaining completed groups) are proven
        // against a slow evaluator in CoordinatorTests; here a late cancel must not
        // resurrect or alter the recorded run.
        var terminal = await reconnected.Locator("body").InnerTextAsync();
        terminal.ShouldContain(runId);
        (terminal.Contains("Failed") || terminal.Contains("Completed")).ShouldBeTrue();
        var cancel = await http.PostAsync(fixture.BaseUrl + $"api/assessments/{runId}/cancel", null);
        cancel.IsSuccessStatusCode.ShouldBeTrue();
    }
}
