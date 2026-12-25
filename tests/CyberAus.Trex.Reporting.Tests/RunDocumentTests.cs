using Shouldly;
using Xunit;

namespace CyberAus.Trex.Reporting.Tests;

/// <summary>203-R01 · T12: a run document validates all four HDF inputs before any projection
/// is computed, and invalid documents are rejected rather than projected.</summary>
public sealed class RunDocumentTests
{
    private static string Fixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", name));

    private static RunDocument Load(string results = "results-run1.json") => RunDocument.Load(
        Fixture("baseline.json"), Fixture("system.json"), Fixture("plan.json"), Fixture(results));

    [Fact]
    public void ValidRunDocumentLoadsAllInputs()
    {
        var document = Load();
        document.RunId.ShouldBe("11111111-1111-4111-8111-111111111111");
        document.Components.Count.ShouldBe(9);
        document.Requirements.Count.ShouldBe(5);
        document.PlanAssessments.Count.ShouldBe(3);
    }

    [Fact]
    public void InvalidResultsDocumentIsRejected()
    {
        Should.Throw<InvalidDataException>(() => RunDocument.Load(
            Fixture("baseline.json"), Fixture("system.json"), Fixture("plan.json"), "{ not json"));
    }

    [Fact]
    public void SummaryCountsFailedAndPassedResultsSeparately()
    {
        var summary = SummaryProjection.Project(Load());
        summary.FailedResults.ShouldBe(22, "21 update failures + 1 database");
        summary.PassedResults.ShouldBe(5);
        summary.SeverityCounts["high"].ShouldBe(21);
        summary.SeverityCounts["critical"].ShouldBe(1);
    }

    [Fact]
    public void CoverageDistinguishesCompletePartialAndUnknown()
    {
        var coverage = CoverageProjection.Project(Load());
        coverage.Count.ShouldBe(3);
        coverage.Single(c => c.BaselineRef == "#fixture-baseline").Status.ShouldBe(CoverageStatus.Complete);
        coverage.Single(c => c.BaselineRef == "#partial-baseline").Status.ShouldBe(CoverageStatus.Partial);
        coverage.Single(c => c.BaselineRef == "#missing-baseline").Status.ShouldBe(CoverageStatus.None);
    }

    [Fact]
    public void UnknownCoverageIsNeverPresentedAsPassed()
    {
        var coverage = CoverageProjection.Project(Load());
        coverage.Single(c => c.BaselineRef == "#missing-baseline").Status.ShouldNotBe(CoverageStatus.Complete);
    }
}
