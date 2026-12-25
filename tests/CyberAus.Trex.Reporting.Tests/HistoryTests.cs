using Shouldly;
using Xunit;

namespace CyberAus.Trex.Reporting.Tests;

/// <summary>203-R01: historical queries are isolated. Storing a newer run never changes an
/// earlier run's projection.</summary>
public sealed class HistoryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-documents-").FullName;

    private static string Fixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", name));

    private static RunDocumentBundle Bundle(string results) => new(
        results == "results-run1.json" ? "11111111-1111-4111-8111-111111111111" : "22222222-2222-4222-8222-222222222222",
        Fixture("baseline.json"), Fixture("system.json"), Fixture("plan.json"), Fixture(results));

    [Fact]
    public async Task EarlierProjectionIsUnchangedAfterANewerRunIsStored()
    {
        var store = new FileRunDocumentStore(_root);
        await store.SaveAsync(Bundle("results-run1.json"));
        var firstBefore = SummaryProjection.Project(RunDocument.Load(
            Fixture("baseline.json"), Fixture("system.json"), Fixture("plan.json"), Fixture("results-run1.json")));
        var coverageBefore = CoverageProjection.Project(RunDocument.Load(
            Fixture("baseline.json"), Fixture("system.json"), Fixture("plan.json"), Fixture("results-run1.json")));

        await store.SaveAsync(Bundle("results-run2.json"));

        var stored = await store.FindAsync("11111111-1111-4111-8111-111111111111");
        stored.ShouldNotBeNull();
        var reloaded = RunDocument.Load(stored!.BaselineJson, stored.SystemJson, stored.PlanJson, stored.ResultsJson);
        SummaryProjection.Project(reloaded).ShouldBeEquivalentTo(firstBefore);
        CoverageProjection.Project(reloaded).ShouldBeEquivalentTo(coverageBefore);
    }

    [Fact]
    public async Task HistoryListsEachRunWithItsOwnOutcome()
    {
        var store = new FileRunDocumentStore(_root);
        await store.SaveAsync(Bundle("results-run1.json"));
        await store.SaveAsync(Bundle("results-run2.json"));

        var history = await new RunHistory(store).ListAsync();
        history.Count.ShouldBe(2);
        history.Single(h => h.RunId == "11111111-1111-4111-8111-111111111111").FailedResults.ShouldBe(22);
        history.Single(h => h.RunId == "22222222-2222-4222-8222-222222222222").FailedResults.ShouldBe(20);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
