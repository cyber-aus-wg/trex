using System.Net.Http.Json;
using Microsoft.Playwright;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Browser.Tests;

[Collection("browser")]
public sealed class WizardBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task OrganisationPageSuggestsWebsiteAndPreservesEntriesOnBack()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "setup/organisation");
        await page.GetByLabel("Organisation name").FillAsync("Example Org");
        await page.GetByLabel("Business email").FillAsync("admin@example.org");
        await page.GetByLabel("Business email").PressAsync("Tab"); // MudTextField binds on change
        await page.GetByText("Suggested website: https://example.org").WaitForAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Use suggestion" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();
        await page.WaitForURLAsync("**/setup/infrastructure");
        await page.GetByRole(AriaRole.Button, new() { Name = "Back" }).ClickAsync();
        await page.WaitForURLAsync("**/setup/organisation");
        (await page.GetByLabel("Organisation name").InputValueAsync()).ShouldBe("Example Org");
    }

    [Fact]
    public async Task WizardSequenceStartsOneAssessment()
    {
        using var http = new HttpClient();
        var saved = await http.PutAsJsonAsync(fixture.BaseUrl + "api/config", new
        {
            organisation = new { name = "Example Org", businessEmail = "admin@example.org", website = "example.org" },
            infrastructure = new { services = Array.Empty<object>(), scope = "www.example.org", exclusions = Array.Empty<string>() },
            toolConfigurations = new Dictionary<string, object>(),
        });
        saved.IsSuccessStatusCode.ShouldBeTrue();

        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "setup/review");
        await page.Locator("input[type=checkbox]").First.CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Start assessment" }).ClickAsync();
        await page.WaitForURLAsync("**/progress", new() { Timeout = 20000 });
        (await page.ContentAsync()).ShouldContain("Assessment progress");
    }
}
