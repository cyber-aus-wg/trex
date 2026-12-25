using CyberAus.Trex.Hdf;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Reporting.Tests;

/// <summary>203-R03 · T13: change classification distinguishes fixed, regressed, new, absent
/// and updated — and never calls an absent requirement fixed. Outputs validate as HDF.</summary>
public sealed class ComparisonTests
{
    private static RunDocument Load(string results) => RunDocument.Load(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "baseline.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "system.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", "plan.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", results)));

    private static ComparisonReport Compare() => new ComparisonService().Compare(Load("results-run1.json"), Load("results-run2.json"));

    [Fact]
    public void FixedRegressedNewAbsentAndUpdatedAreClassified()
    {
        var report = Compare();
        report.Changes.Single(c => c.RequirementId == "REQ-UPDATE-1" && c.ResourceId.EndsWith("000000000001"))
            .State.ShouldBe(ChangeState.Fixed, "device-1 passed on the second run");
        report.Changes.Single(c => c.RequirementId == "REQ-UPDATE-2" && c.ResourceId.EndsWith("000000000003"))
            .State.ShouldBe(ChangeState.Regressed, "device-3 passed in run 1 and failed in run 2");
        report.Changes.Single(c => c.RequirementId == "REQ-NET-2").State.ShouldBe(ChangeState.New);
        report.Changes.Where(c => c.RequirementId == "REQ-SSH-1").All(c => c.State == ChangeState.Absent).ShouldBeTrue();
        report.Changes.Single(c => c.RequirementId == "REQ-DB-ENC-1").State.ShouldBe(ChangeState.Updated);
    }

    [Fact]
    public void AbsentIsNeverReportedAsFixed()
    {
        Compare().Changes.Where(c => c.RequirementId == "REQ-SSH-1").All(c => c.State != ChangeState.Fixed).ShouldBeTrue();
    }

    [Fact]
    public void ComparisonDocumentValidatesAndCountsAgree()
    {
        var report = Compare();
        HdfValidator.Validate(HdfDocumentType.Comparison, report.ComparisonJson).IsValid.ShouldBeTrue();
        report.ComparisonJson.ShouldContain("\"fixed\"");
        report.Summary.Fixed.ShouldBeGreaterThan(0);
        report.Summary.Regressed.ShouldBe(1);
        report.Summary.New.ShouldBe(2, "REQ-NET-2 and REQ-NET-1 on a new resource");
    }

    [Fact]
    public void ChangeEventsValidate()
    {
        foreach (var changeEvent in Compare().ChangeEvents)
        {
            HdfValidator.Validate(HdfDocumentType.RequirementChangeEvent, changeEvent).IsValid
                .ShouldBeTrue($"change event for {changeEvent}");
        }
    }

    [Fact]
    public void OriginalDocumentsArePreserved()
    {
        var before = Load("results-run1.json");
        var after = Load("results-run2.json");
        _ = new ComparisonService().Compare(before, after);
        before.Results.GetRawText().ShouldContain("11111111-1111-4111-8111-111111111111");
        after.Results.GetRawText().ShouldContain("22222222-2222-4222-8222-222222222222");
    }

    [Fact]
    public void SingleRunNeedsNoComparison()
    {
        var document = Load("results-run1.json");
        new ComparisonService().Compare(document, document).Changes.All(c => c.State == ChangeState.Unchanged).ShouldBeTrue();
    }
}
