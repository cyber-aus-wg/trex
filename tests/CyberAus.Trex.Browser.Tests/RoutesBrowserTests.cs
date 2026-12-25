using Microsoft.Playwright;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Browser.Tests;

[Collection("browser")]
public sealed class RoutesBrowserTests(BrowserFixture fixture)
{
    public static TheoryData<string, string> Routes => new()
    {
        { "/", "Security overview" },
        { "/setup/organisation", "Your organisation" },
        { "/setup/infrastructure", "Your infrastructure" },
        { "/setup/review", "Review and start" },
        { "/inventory", "Inventory" },
        { "/inventory/asset-1", "Asset asset-1" },
        { "/assessments", "Assessments" },
        { "/assessments/00000000-0000-0000-0000-000000000000", "Assessment report" },
        { "/remediation", "Remediation" },
        { "/remediation/action-1", "Corrective action action-1" },
        { "/settings", "Settings" },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task RouteRendersItsHeading(string route, string heading)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + route.TrimStart('/'));
        await page.GetByText(heading, new() { Exact = false }).First.WaitForAsync();
    }

    [Fact]
    public async Task ProgressRouteRendersForAnUnknownRun()
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "assessments/00000000-0000-0000-0000-000000000000/progress");
        await page.GetByText("Assessment progress").WaitForAsync();
    }
}
