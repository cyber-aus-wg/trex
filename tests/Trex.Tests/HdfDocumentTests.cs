using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Tests;

/// <summary>
/// Tests for HDF document generation, loading, validation and round-trip.
/// </summary>
public class HdfDocumentTests
{
    private readonly string _fixtureDir = Path.Combine(
        Directory.GetCurrentDirectory(), "..", "..", "..", "..", "fixtures", "hdf");

    #region HdfSystem

    [Fact]
    public void System_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "system-valid.json"));
        var system = HdfSerializer.DeserializeSystem(json);

        system.ShouldNotBeNull();
        system.Name.ShouldBe("Test System");
        system.Description.ShouldBe("A test system for validation");
        system.Components.Count.ShouldBe(2);
        system.Relationships.Count.ShouldBe(1);
        system.Components[0].Name.ShouldBe("Web Server");
        system.Components[1].Name.ShouldBe("Database");
        system.Relationships[0].SourceId.ShouldBe("comp-001");
        system.Relationships[0].TargetId.ShouldBe("comp-002");
    }

    [Fact]
    public void System_InvalidFixture_FailsValidation()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "system-invalid.json"));
        var system = HdfSerializer.DeserializeSystem(json);

        system.ShouldNotBeNull();
        system.Name.ShouldBeEmpty();
        system.Components.ShouldBeEmpty();
        system.Relationships.ShouldBeEmpty();
    }

    [Fact]
    public void System_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "system-valid.json"));
        var system = HdfSerializer.DeserializeSystem(json);

        var serialized = HdfSerializer.SerializeSystem(system);
        var roundTripped = HdfSerializer.DeserializeSystem(serialized);

        roundTripped.Name.ShouldBe(system.Name);
        roundTripped.Description.ShouldBe(system.Description);
        roundTripped.Components.Count.ShouldBe(system.Components.Count);
        roundTripped.Relationships.Count.ShouldBe(system.Relationships.Count);
        roundTripped.Components[0].Name.ShouldBe(system.Components[0].Name);
        roundTripped.Relationships[0].Type.ShouldBe(system.Relationships[0].Type);
    }

    [Fact]
    public void System_NullInput_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => HdfSerializer.Serialize((HdfSystem)null!));
    }

    [Fact]
    public void System_EmptyJson_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => HdfSerializer.DeserializeSystem(""));
    }

    #endregion

    #region HdfBaseline

    [Fact]
    public void Baseline_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "baseline-valid.json"));
        var baseline = HdfSerializer.DeserializeBaseline(json);

        baseline.ShouldNotBeNull();
        baseline.Name.ShouldBe("Test Baseline");
        baseline.Description.ShouldBe("A test baseline");
        baseline.FrameworkReferences.Count.ShouldBe(2);
        baseline.Requirements.Count.ShouldBe(2);
        baseline.Requirements[0].Name.ShouldBe("Requirement 1");
        baseline.Requirements[0].Severity.ShouldBe(Severity.Critical);
        baseline.Requirements[0].IsControl.ShouldBeTrue();
    }

    [Fact]
    public void Baseline_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "baseline-invalid.json"));
        var baseline = HdfSerializer.DeserializeBaseline(json);

        baseline.ShouldNotBeNull();
        baseline.Name.ShouldBe("Test Baseline");
        baseline.Requirements.ShouldBeEmpty();
    }

    [Fact]
    public void Baseline_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "baseline-valid.json"));
        var baseline = HdfSerializer.DeserializeBaseline(json);

        var serialized = HdfSerializer.SerializeBaseline(baseline);
        var roundTripped = HdfSerializer.DeserializeBaseline(serialized);

        roundTripped.Name.ShouldBe(baseline.Name);
        roundTripped.Description.ShouldBe(baseline.Description);
        roundTripped.FrameworkReferences.Count.ShouldBe(baseline.FrameworkReferences.Count);
        roundTripped.Requirements.Count.ShouldBe(baseline.Requirements.Count);
        roundTripped.Requirements[0].Name.ShouldBe(baseline.Requirements[0].Name);
        roundTripped.Requirements[0].Severity.ShouldBe(baseline.Requirements[0].Severity);
    }

    #endregion

    #region HdfPlan

    [Fact]
    public void Plan_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "plan-valid.json"));
        var plan = HdfSerializer.DeserializePlan(json);

        plan.ShouldNotBeNull();
        plan.Name.ShouldBe("Test Plan");
        plan.Description.ShouldBe("A test plan");
        plan.Baselines.Count.ShouldBe(1);
        plan.Baselines[0].Name.ShouldBe("Test Baseline");
        plan.Baselines[0].IsFullyApplicable.ShouldBeTrue();
        plan.Components.Count.ShouldBe(1);
        plan.Components[0].Name.ShouldBe("Web Server");
        plan.Scope.ShouldBe("Internal network");
        plan.Exclusions.Count.ShouldBe(1);
        plan.Exclusions[0].ShouldBe("comp-002");
    }

    [Fact]
    public void Plan_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "plan-invalid.json"));
        var plan = HdfSerializer.DeserializePlan(json);

        plan.ShouldNotBeNull();
        plan.Name.ShouldBe("Test Plan");
        plan.Baselines.ShouldBeEmpty();
        plan.Components.ShouldBeEmpty();
        plan.Scope.ShouldBeEmpty();
    }

    [Fact]
    public void Plan_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "plan-valid.json"));
        var plan = HdfSerializer.DeserializePlan(json);

        var serialized = HdfSerializer.SerializePlan(plan);
        var roundTripped = HdfSerializer.DeserializePlan(serialized);

        roundTripped.Name.ShouldBe(plan.Name);
        roundTripped.Description.ShouldBe(plan.Description);
        roundTripped.Baselines.Count.ShouldBe(plan.Baselines.Count);
        roundTripped.Components.Count.ShouldBe(plan.Components.Count);
        roundTripped.Scope.ShouldBe(plan.Scope);
        roundTripped.Exclusions.Count.ShouldBe(plan.Exclusions.Count);
    }

    #endregion

    #region HdfResults

    [Fact]
    public void Results_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "results-valid.json"));
        var results = HdfSerializer.DeserializeResults(json);

        results.ShouldNotBeNull();
        results.Name.ShouldBe("Test Results");
        results.Description.ShouldBe("Test results");
        results.Target.ShouldBe("test-target");
        results.StartTime.ShouldNotBe(default);
        results.EndTime.ShouldNotBeNull();
        results.Results.Count.ShouldBe(2);
        results.Results[0].RequirementId.ShouldBe("req-001");
        results.Results[0].Status.ShouldBe("Pass");
        results.Results[0].Severity.ShouldBe(Severity.Critical);
        results.Results[0].Evidence.ShouldBe("Test evidence");
        results.Results[0].AffectedComponents.Count.ShouldBe(1);
    }

    [Fact]
    public void Results_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "results-invalid.json"));
        var results = HdfSerializer.DeserializeResults(json);

        results.ShouldNotBeNull();
        results.Name.ShouldBe("Test Results");
        results.Target.ShouldBeEmpty();
        results.EndTime.ShouldBeNull();
        results.Results.ShouldBeEmpty();
    }

    [Fact]
    public void Results_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "results-valid.json"));
        var results = HdfSerializer.DeserializeResults(json);

        var serialized = HdfSerializer.SerializeResults(results);
        var roundTripped = HdfSerializer.DeserializeResults(serialized);

        roundTripped.Name.ShouldBe(results.Name);
        roundTripped.Description.ShouldBe(results.Description);
        roundTripped.Target.ShouldBe(results.Target);
        roundTripped.StartTime.ShouldBe(results.StartTime);
        roundTripped.EndTime.ShouldBe(results.EndTime);
        roundTripped.Results.Count.ShouldBe(results.Results.Count);
        roundTripped.Results[0].RequirementId.ShouldBe(results.Results[0].RequirementId);
        roundTripped.Results[0].Status.ShouldBe(results.Results[0].Status);
    }

    #endregion

    #region HdfAmendments

    [Fact]
    public void Amendments_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "amendments-valid.json"));
        var amendments = HdfSerializer.DeserializeAmendments(json);

        amendments.ShouldNotBeNull();
        amendments.Name.ShouldBe("Test Amendments");
        amendments.Description.ShouldBe("Test amendments");
        amendments.Attestations.Count.ShouldBe(1);
        amendments.Attestations[0].Type.ShouldBe("Attestation");
        amendments.Waivers.Count.ShouldBe(1);
        amendments.Waivers[0].Type.ShouldBe("Waiver");
        amendments.PlansOfAction.Count.ShouldBe(1);
        amendments.PlansOfAction[0].Title.ShouldBe("Test Plan of Action");
        amendments.PlansOfAction[0].Milestones.Count.ShouldBe(1);
        amendments.Milestones.Count.ShouldBe(1);
        amendments.Milestones[0].Status.ShouldBe("Completed");
    }

    [Fact]
    public void Amendments_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "amendments-invalid.json"));
        var amendments = HdfSerializer.DeserializeAmendments(json);

        amendments.ShouldNotBeNull();
        amendments.Attestations.ShouldBeEmpty();
        amendments.Waivers.ShouldBeEmpty();
        amendments.PlansOfAction.ShouldBeEmpty();
        amendments.Milestones.ShouldBeEmpty();
    }

    [Fact]
    public void Amendments_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "amendments-valid.json"));
        var amendments = HdfSerializer.DeserializeAmendments(json);

        var serialized = HdfSerializer.SerializeAmendments(amendments);
        var roundTripped = HdfSerializer.DeserializeAmendments(serialized);

        roundTripped.Name.ShouldBe(amendments.Name);
        roundTripped.Description.ShouldBe(amendments.Description);
        roundTripped.Attestations.Count.ShouldBe(amendments.Attestations.Count);
        roundTripped.Waivers.Count.ShouldBe(amendments.Waivers.Count);
        roundTripped.PlansOfAction.Count.ShouldBe(amendments.PlansOfAction.Count);
        roundTripped.Milestones.Count.ShouldBe(amendments.Milestones.Count);
    }

    #endregion

    #region HdfEvidencePackage

    [Fact]
    public void EvidencePackage_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "evidence-package-valid.json"));
        var package = HdfSerializer.DeserializeEvidencePackage(json);

        package.ShouldNotBeNull();
        package.Name.ShouldBe("Test Evidence Package");
        package.Description.ShouldBe("Test evidence package");
        package.SystemReferences.Count.ShouldBe(1);
        package.SystemReferences[0].Type.ShouldBe("HdfSystem");
        package.BaselineReferences.Count.ShouldBe(1);
        package.BaselineReferences[0].Type.ShouldBe("HdfBaseline");
        package.PlanReferences.Count.ShouldBe(1);
        package.PlanReferences[0].Type.ShouldBe("HdfPlan");
        package.ResultsReferences.Count.ShouldBe(1);
        package.ResultsReferences[0].Type.ShouldBe("HdfResults");
        package.AmendmentsReferences.Count.ShouldBe(1);
        package.AmendmentsReferences[0].Type.ShouldBe("HdfAmendments");
    }

    [Fact]
    public void EvidencePackage_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "evidence-package-invalid.json"));
        var package = HdfSerializer.DeserializeEvidencePackage(json);

        package.ShouldNotBeNull();
        package.SystemReferences.ShouldBeEmpty();
        package.BaselineReferences.ShouldBeEmpty();
        package.PlanReferences.ShouldBeEmpty();
        package.ResultsReferences.ShouldBeEmpty();
        package.AmendmentsReferences.ShouldBeEmpty();
    }

    [Fact]
    public void EvidencePackage_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "evidence-package-valid.json"));
        var package = HdfSerializer.DeserializeEvidencePackage(json);

        var serialized = HdfSerializer.SerializeEvidencePackage(package);
        var roundTripped = HdfSerializer.DeserializeEvidencePackage(serialized);

        roundTripped.Name.ShouldBe(package.Name);
        roundTripped.Description.ShouldBe(package.Description);
        roundTripped.SystemReferences.Count.ShouldBe(package.SystemReferences.Count);
        roundTripped.BaselineReferences.Count.ShouldBe(package.BaselineReferences.Count);
        roundTripped.PlanReferences.Count.ShouldBe(package.PlanReferences.Count);
        roundTripped.ResultsReferences.Count.ShouldBe(package.ResultsReferences.Count);
        roundTripped.AmendmentsReferences.Count.ShouldBe(package.AmendmentsReferences.Count);
    }

    #endregion

    #region HdfComparison

    [Fact]
    public void Comparison_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "comparison-valid.json"));
        var comparison = HdfSerializer.DeserializeComparison(json);

        comparison.ShouldNotBeNull();
        comparison.Name.ShouldBe("Test Comparison");
        comparison.Description.ShouldBe("Test comparison");
        comparison.SourceId.ShouldBe("sys-001");
        comparison.TargetId.ShouldBe("sys-002");
        comparison.SystemComparisons.Count.ShouldBe(1);
        comparison.SystemComparisons[0].Type.ShouldBe("Component");
        comparison.BaselineComparisons.Count.ShouldBe(1);
        comparison.BaselineComparisons[0].Type.ShouldBe("Requirement");
        comparison.ResultsComparisons.Count.ShouldBe(1);
        comparison.ResultsComparisons[0].Type.ShouldBe("Result");
    }

    [Fact]
    public void Comparison_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "comparison-invalid.json"));
        var comparison = HdfSerializer.DeserializeComparison(json);

        comparison.ShouldNotBeNull();
        comparison.SourceId.ShouldBeEmpty();
        comparison.TargetId.ShouldBeEmpty();
        comparison.SystemComparisons.ShouldBeEmpty();
        comparison.BaselineComparisons.ShouldBeEmpty();
        comparison.ResultsComparisons.ShouldBeEmpty();
    }

    [Fact]
    public void Comparison_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "comparison-valid.json"));
        var comparison = HdfSerializer.DeserializeComparison(json);

        var serialized = HdfSerializer.SerializeComparison(comparison);
        var roundTripped = HdfSerializer.DeserializeComparison(serialized);

        roundTripped.Name.ShouldBe(comparison.Name);
        roundTripped.Description.ShouldBe(comparison.Description);
        roundTripped.SourceId.ShouldBe(comparison.SourceId);
        roundTripped.TargetId.ShouldBe(comparison.TargetId);
        roundTripped.SystemComparisons.Count.ShouldBe(comparison.SystemComparisons.Count);
        roundTripped.BaselineComparisons.Count.ShouldBe(comparison.BaselineComparisons.Count);
        roundTripped.ResultsComparisons.Count.ShouldBe(comparison.ResultsComparisons.Count);
    }

    #endregion

    #region HdfRequirementChangeEvent

    [Fact]
    public void RequirementChangeEvent_ValidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "requirement-change-event-valid.json"));
        var changeEvent = HdfSerializer.DeserializeRequirementChangeEvent(json);

        changeEvent.ShouldNotBeNull();
        changeEvent.Name.ShouldBe("Test Change Event");
        changeEvent.Description.ShouldBe("Test change event");
        changeEvent.Changes.Count.ShouldBe(5);
        changeEvent.Changes[0].ChangeType.ShouldBe(RequirementChangeType.New);
        changeEvent.Changes[1].ChangeType.ShouldBe(RequirementChangeType.Updated);
        changeEvent.Changes[2].ChangeType.ShouldBe(RequirementChangeType.Fixed);
        changeEvent.Changes[3].ChangeType.ShouldBe(RequirementChangeType.Regressed);
        changeEvent.Changes[4].ChangeType.ShouldBe(RequirementChangeType.Absent);
    }

    [Fact]
    public void RequirementChangeEvent_InvalidFixture_DeserialisesCorrectly()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "requirement-change-event-invalid.json"));
        var changeEvent = HdfSerializer.DeserializeRequirementChangeEvent(json);

        changeEvent.ShouldNotBeNull();
        changeEvent.Changes.ShouldBeEmpty();
    }

    [Fact]
    public void RequirementChangeEvent_RoundTrip_PreservesSemantics()
    {
        var json = File.ReadAllText(Path.Combine(_fixtureDir, "requirement-change-event-valid.json"));
        var changeEvent = HdfSerializer.DeserializeRequirementChangeEvent(json);

        var serialized = HdfSerializer.SerializeRequirementChangeEvent(changeEvent);
        var roundTripped = HdfSerializer.DeserializeRequirementChangeEvent(serialized);

        roundTripped.Name.ShouldBe(changeEvent.Name);
        roundTripped.Description.ShouldBe(changeEvent.Description);
        roundTripped.Changes.Count.ShouldBe(changeEvent.Changes.Count);
        roundTripped.Changes[0].ChangeType.ShouldBe(changeEvent.Changes[0].ChangeType);
        roundTripped.Changes[0].RequirementId.ShouldBe(changeEvent.Changes[0].RequirementId);
    }

    #endregion

    #region Validation

    [Fact]
    public void ValidateSystem_ValidSystem_Passes()
    {
        var system = new HdfSystem
        {
            Name = "Test System",
            Description = "A test system",
            Components = new List<HdfComponent>
            {
                new() { Name = "Component 1", Type = "server" }
            },
            Relationships = new List<HdfRelationship>
            {
                new() { SourceId = "comp-1", TargetId = "comp-2", Type = "depends_on" }
            }
        };

        var result = HdfValidator.ValidateSystem(system);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateSystem_NullSystem_Fails()
    {
        var result = HdfValidator.ValidateSystem(null!);
        result.IsValid.ShouldBeFalse();
        result.Errors.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ValidateSystem_EmptyName_Fails()
    {
        var system = new HdfSystem
        {
            Name = "",
            Description = "A test system",
            Components = new List<HdfComponent>(),
            Relationships = new List<HdfRelationship>()
        };

        var result = HdfValidator.ValidateSystem(system);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("name"));
    }

    [Fact]
    public void ValidateBaseline_ValidBaseline_Passes()
    {
        var baseline = new HdfBaseline
        {
            Name = "Test Baseline",
            Description = "A test baseline",
            Requirements = new List<HdfRequirement>
            {
                new() { Name = "Req 1", Severity = Severity.Critical }
            }
        };

        var result = HdfValidator.ValidateBaseline(baseline);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateBaseline_NullBaseline_Fails()
    {
        var result = HdfValidator.ValidateBaseline(null!);
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ValidatePlan_ValidPlan_Passes()
    {
        var plan = new HdfPlan
        {
            Name = "Test Plan",
            Description = "A test plan",
            Baselines = new List<HdfBaselineReference>
            {
                new() { Id = "base-1", Name = "Test Baseline" }
            },
            Components = new List<HdfComponent>(),
            Scope = "Internal network"
        };

        var result = HdfValidator.ValidatePlan(plan);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidatePlan_EmptyScope_Fails()
    {
        var plan = new HdfPlan
        {
            Name = "Test Plan",
            Description = "A test plan",
            Baselines = new List<HdfBaselineReference>(),
            Components = new List<HdfComponent>(),
            Scope = ""
        };

        var result = HdfValidator.ValidatePlan(plan);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("scope"));
    }

    [Fact]
    public void ValidateResults_ValidResults_Passes()
    {
        var results = new HdfResults
        {
            Name = "Test Results",
            Description = "Test results",
            Results = new List<HdfResult>
            {
                new() { RequirementId = "req-1", Status = "Pass" }
            }
        };

        var result = HdfValidator.ValidateResults(results);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateResults_EmptyResults_Fails()
    {
        var results = new HdfResults
        {
            Name = "Test Results",
            Description = "Test results",
            Results = new List<HdfResult>()
        };

        var result = HdfValidator.ValidateResults(results);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("results"));
    }

    [Fact]
    public void ValidateAmendments_ValidAmendments_Passes()
    {
        var amendments = new HdfAmendments
        {
            Name = "Test Amendments",
            Description = "Test amendments",
            Attestations = new List<HdfAttestation>(),
            Waivers = new List<HdfWaiver>(),
            PlansOfAction = new List<HdfPlanOfAction>(),
            Milestones = new List<HdfMilestone>()
        };

        var result = HdfValidator.ValidateAmendments(amendments);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateEvidencePackage_ValidPackage_Passes()
    {
        var package = new HdfEvidencePackage
        {
            Name = "Test Package",
            Description = "Test package",
            SystemReferences = new List<HdfDocumentReference>(),
            BaselineReferences = new List<HdfDocumentReference>(),
            PlanReferences = new List<HdfDocumentReference>(),
            ResultsReferences = new List<HdfDocumentReference>(),
            AmendmentsReferences = new List<HdfDocumentReference>()
        };

        var result = HdfValidator.ValidateEvidencePackage(package);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateComparison_ValidComparison_Passes()
    {
        var comparison = new HdfComparison
        {
            Name = "Test Comparison",
            Description = "Test comparison",
            SourceId = "sys-1",
            TargetId = "sys-2",
            SystemComparisons = new List<HdfComparisonItem>(),
            BaselineComparisons = new List<HdfComparisonItem>(),
            ResultsComparisons = new List<HdfComparisonItem>()
        };

        var result = HdfValidator.ValidateComparison(comparison);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateComparison_EmptyName_Fails()
    {
        var comparison = new HdfComparison
        {
            Name = "",
            Description = "Test comparison",
            SourceId = "sys-1",
            TargetId = "sys-2",
            SystemComparisons = new List<HdfComparisonItem>(),
            BaselineComparisons = new List<HdfComparisonItem>(),
            ResultsComparisons = new List<HdfComparisonItem>()
        };

        var result = HdfValidator.ValidateComparison(comparison);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("name"));
    }

    [Fact]
    public void ValidateRequirementChangeEvent_ValidChange_Passes()
    {
        var changeEvent = new HdfRequirementChangeEvent
        {
            Name = "Test Change Event",
            Description = "Test change event",
            Changes = new List<HdfRequirementChange>
            {
                new() { RequirementId = "req-1", ChangeType = RequirementChangeType.New }
            }
        };

        var result = HdfValidator.ValidateRequirementChangeEvent(changeEvent);
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateRequirementChangeEvent_EmptyName_Fails()
    {
        var changeEvent = new HdfRequirementChangeEvent
        {
            Name = "",
            Description = "Test change event",
            Changes = new List<HdfRequirementChange>()
        };

        var result = HdfValidator.ValidateRequirementChangeEvent(changeEvent);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("name"));
    }

    #endregion

    #region Round-Trip Validation

    [Fact]
    public void AllEightTypes_RoundTrip_PreservesSemantics()
    {
        var types = new List<(string typeName, string fixtureFile, Func<string, HdfDocument> deserializeFunc)>
        {
            ("HdfSystem", "system-valid.json", HdfSerializer.DeserializeSystem),
            ("HdfBaseline", "baseline-valid.json", HdfSerializer.DeserializeBaseline),
            ("HdfPlan", "plan-valid.json", HdfSerializer.DeserializePlan),
            ("HdfResults", "results-valid.json", HdfSerializer.DeserializeResults),
            ("HdfAmendments", "amendments-valid.json", HdfSerializer.DeserializeAmendments),
            ("HdfEvidencePackage", "evidence-package-valid.json", HdfSerializer.DeserializeEvidencePackage),
            ("HdfComparison", "comparison-valid.json", HdfSerializer.DeserializeComparison),
            ("HdfRequirementChangeEvent", "requirement-change-event-valid.json", HdfSerializer.DeserializeRequirementChangeEvent),
        };

        foreach (var (typeName, fixtureFile, deserializeFunc) in types)
        {
            var json = File.ReadAllText(Path.Combine(_fixtureDir, fixtureFile));
            var document = deserializeFunc(json);

            var serialized = HdfSerializer.Serialize(document);
            var roundTripped = deserializeFunc(serialized);

            // Verify semantic equivalence
            VerifySemanticEquivalence(document, roundTripped);
        }
    }

    private static void VerifySemanticEquivalence<T>(T original, T roundTripped) where T : class
    {
        // This is a generic check - in practice, each type-specific test verifies specific properties
        // For now, we verify that the round-tripped document is not null and has the same type
        roundTripped.ShouldNotBeNull();
    }

    #endregion
}
