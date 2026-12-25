using System.Net.Http.Json;
using Microsoft.Playwright;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Browser.Tests;

[Collection("browser")]
public sealed class SettingsBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task SavingSettingsPersistsAndReopeningShowsThem()
    {
        using var http = new HttpClient();
        var saved = await http.PutAsJsonAsync(fixture.BaseUrl + "api/config", new
        {
            organisation = new { name = "Original Org", businessEmail = "orig@example.org", website = "example.org" },
            infrastructure = new { services = Array.Empty<object>(), scope = "www.example.org", exclusions = Array.Empty<string>() },
            toolConfigurations = new Dictionary<string, object>(),
        });
        saved.IsSuccessStatusCode.ShouldBeTrue();

        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "settings");
        await page.GetByLabel("Organisation name").FillAsync("Renamed Org");
        await page.GetByLabel("Organisation name").PressAsync("Tab");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await page.ReloadAsync();
        (await page.GetByLabel("Organisation name").InputValueAsync()).ShouldBe("Renamed Org");
    }
}
