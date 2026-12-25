using System.Text.Json;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Reporting.Tests;

/// <summary>203-R02 · T12: findings group by corrective action with finding and distinct-asset
/// counts kept separate, and drill-downs agree with the source.</summary>
public sealed class ActionsTests
{
    private static RunDocument Load(string results = "results-run1.json") => RunDocument.Load(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "baseline.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "system.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "plan.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", results)));

    [Fact]
    public void TwentyOneFindingsGroupIntoOneActionWithEightDistinctAssets()
    {
        var actions = CorrectiveActionsProjection.Project(Load());
        var update = actions.Single(a => a.ActionKey == "apply-os-updates");
        update.Findings.Count.ShouldBe(21);
        update.DistinctAssetCount.ShouldBe(8);
        update.MaxSeverity.ShouldBe("high");
        update.GuidanceMissing.ShouldBeFalse();
    }

    [Fact]
    public void FindingsAndActionsAreCountedSeparately()
    {
        var actions = CorrectiveActionsProjection.Project(Load());
        actions.Count.ShouldBe(2, "one action per distinct corrective guidance among failed findings");
        actions.Sum(a => a.Findings.Count).ShouldBe(22);
        actions.Sum(a => a.DistinctAssetCount).ShouldBe(9, "assets are counted per action, not globally");
    }

    [Fact]
    public void OneAssetCanBelongToSeveralActions()
    {
        var document = RunDocument.Load(
            """{"name":"b","requirements":[{"id":"R1","impact":0.5,"tags":{"action":"a1","category":"patching"},"descriptions":[{"label":"default","data":"d1"}]},{"id":"R2","impact":0.5,"tags":{"action":"a2","category":"access"},"descriptions":[{"label":"default","data":"d2"}]}]}""",
            """{"name":"s","components":[{"componentId":"10000000-0000-4000-8000-000000000001","name":"host-1","type":"host"}]}""",
            """{"name":"p","assessments":[{"baselineRef":"#b","description":"d"}]}""",
            """{"id":"33333333-3333-4333-8333-333333333333","baselines":[{"name":"b","requirements":[{"id":"R1","impact":0.5,"tags":{},"descriptions":[{"label":"default","data":"d1"}],"results":[{"status":"failed","codeDesc":"x","startTime":"2026-12-25T09:00:00Z","resourceId":"10000000-0000-4000-8000-000000000001"}]},{"id":"R2","impact":0.5,"tags":{},"descriptions":[{"label":"default","data":"d2"}],"results":[{"status":"failed","codeDesc":"x","startTime":"2026-12-25T09:00:00Z","resourceId":"10000000-0000-4000-8000-000000000001"}]}]}]}""");
        var actions = CorrectiveActionsProjection.Project(document);
        actions.Count.ShouldBe(2);
        actions.All(a => a.DistinctAssetCount == 1).ShouldBeTrue();
        actions.All(a => a.GuidanceMissing).ShouldBeTrue("no fix descriptions were supplied");
    }

    [Fact]
    public void FindingsQueryFiltersBySeverityAndSearches()
    {
        var page = FindingsProjection.Query(Load(), severity: "critical", page: 1, pageSize: 10);
        page.Total.ShouldBe(1);
        page.Items[0].RequirementId.ShouldBe("REQ-DB-ENC-1");

        var searched = FindingsProjection.Query(Load(), search: "REQ-UPDATE-1", page: 1, pageSize: 5);
        searched.Total.ShouldBe(21);
        searched.Items.Count.ShouldBe(5);
    }
}
