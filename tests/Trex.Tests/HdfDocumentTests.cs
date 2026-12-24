using System.Text.Json;
using System.Text.Json.Nodes;
using CyberAus.Trex.Hdf;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Tests;

/// <summary>200-R01: the eight HDF document families (design tests T01 and T02).</summary>
public class HdfDocumentTests
{
    public static TheoryData<HdfDocumentType, string> Families => new()
    {
        { HdfDocumentType.Results, "results" },
        { HdfDocumentType.Baseline, "baseline" },
        { HdfDocumentType.System, "system" },
        { HdfDocumentType.Plan, "plan" },
        { HdfDocumentType.Amendments, "amendments" },
        { HdfDocumentType.EvidencePackage, "evidence-package" },
        { HdfDocumentType.Comparison, "comparison" },
        { HdfDocumentType.RequirementChangeEvent, "requirement-change-event" },
    };

    private static string Fixture(string family) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "hdf", $"{family}-valid.json"));

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    private static string LoadAndSerialize(HdfDocumentType type, string json) => type switch
    {
        HdfDocumentType.Results => HdfSerializer.Serialize(HdfSerializer.Load<HdfResults>(json)),
        HdfDocumentType.Baseline => HdfSerializer.Serialize(HdfSerializer.Load<HdfBaseline>(json)),
        HdfDocumentType.System => HdfSerializer.Serialize(HdfSerializer.Load<HdfSystem>(json)),
        HdfDocumentType.Plan => HdfSerializer.Serialize(HdfSerializer.Load<HdfPlan>(json)),
        HdfDocumentType.Amendments => HdfSerializer.Serialize(HdfSerializer.Load<HdfAmendments>(json)),
        HdfDocumentType.EvidencePackage => HdfSerializer.Serialize(HdfSerializer.Load<HdfEvidencePackage>(json)),
        HdfDocumentType.Comparison => HdfSerializer.Serialize(HdfSerializer.Load<HdfComparison>(json)),
        HdfDocumentType.RequirementChangeEvent => HdfSerializer.Serialize(HdfSerializer.Load<HdfRequirementChangeEvent>(json)),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    [Theory, MemberData(nameof(Families))]
    public void ValidDocument_PassesSchema(HdfDocumentType type, string family) =>
        HdfValidator.Validate(type, Fixture(family)).Errors.ShouldBeEmpty();

    [Theory, MemberData(nameof(Families))]
    public void ValidDocument_RoundTripsWithoutLoss(HdfDocumentType type, string family)
    {
        var source = Fixture(family);
        var emitted = LoadAndSerialize(type, source);

        // scripts/verify-hdf.sh sets this so an independent validator can recheck the output.
        if (Environment.GetEnvironmentVariable("TREX_HDF_EMIT") is { Length: > 0 } directory)
        {
            File.WriteAllText(Path.Combine(directory, $"{family}.json"), emitted);
        }

        HdfValidator.Validate(type, emitted).Errors.ShouldBeEmpty();
        JsonElement.DeepEquals(Parse(source), Parse(emitted)).ShouldBeTrue(emitted);
    }

    [Theory, MemberData(nameof(Families))]
    public void UnknownProperty_IsRejectedBeforeLoading(HdfDocumentType type, string family)
    {
        var node = JsonNode.Parse(Fixture(family))!.AsObject();
        node["notInTheSchema"] = true;

        var error = Should.Throw<HdfValidationException>(() => LoadAndSerialize(type, node.ToJsonString()));

        error.DocumentType.ShouldBe(type);
        error.Errors.ShouldContain(e => e.InstanceLocation.Contains("notInTheSchema"));
    }

    [Theory]
    [InlineData(HdfDocumentType.Results, "results", "baselines")]
    [InlineData(HdfDocumentType.Baseline, "baseline", "requirements")]
    [InlineData(HdfDocumentType.System, "system", "name")]
    [InlineData(HdfDocumentType.Plan, "plan", "assessments")]
    [InlineData(HdfDocumentType.Amendments, "amendments", "overrides")]
    [InlineData(HdfDocumentType.EvidencePackage, "evidence-package", "name")]
    [InlineData(HdfDocumentType.Comparison, "comparison", "formatVersion")]
    [InlineData(HdfDocumentType.RequirementChangeEvent, "requirement-change-event", "requirementId")]
    public void MissingRequiredProperty_IsInvalid(HdfDocumentType type, string family, string property)
    {
        var node = JsonNode.Parse(Fixture(family))!.AsObject();
        node.Remove(property).ShouldBeTrue();

        HdfValidator.Validate(type, node.ToJsonString()).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void InvalidNestedRequirement_IsAttributedToItsLocation()
    {
        var node = JsonNode.Parse(Fixture("baseline"))!;
        node["requirements"]![1]!["impact"] = "very bad";

        var error = Should.Throw<HdfValidationException>(() => HdfSerializer.Load<HdfBaseline>(node.ToJsonString()));

        error.Errors.ShouldContain(e => e.InstanceLocation.Contains("requirements/1/impact"));
        error.Message.ShouldNotContain("very bad");
    }

    [Fact]
    public void ChangeEventWithUnknownState_IsAttributedToItsLocation()
    {
        var node = JsonNode.Parse(Fixture("requirement-change-event"))!;
        node["state"] = "exploded";

        var result = HdfValidator.Validate(HdfDocumentType.RequirementChangeEvent, node.ToJsonString());

        result.Errors.ShouldContain(e => e.InstanceLocation.Contains("state"));
    }

    [Fact]
    public void NewChangeEvent_KeepsItsRequiredExplicitNull()
    {
        var node = JsonNode.Parse(Fixture("requirement-change-event"))!;
        node["state"] = "new";
        node["before"] = null;
        var source = node.ToJsonString();

        var emitted = LoadAndSerialize(HdfDocumentType.RequirementChangeEvent, source);

        Parse(emitted).GetProperty("before"u8).ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void MalformedDocument_IsInvalid(string json) =>
        HdfValidator.Validate(HdfDocumentType.Results, json).IsValid.ShouldBeFalse();

    [Fact]
    public void SerialisingAnIncompleteDocument_Fails() =>
        Should.Throw<HdfValidationException>(() => HdfSerializer.Serialize(new HdfPlan()));
}
