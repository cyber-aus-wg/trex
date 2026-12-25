using System.Text.Json;
using System.Text.Json.Nodes;
using CyberAus.Trex;
using CyberAus.Trex.Hdf;

namespace CyberAus.Trex.Assessment;

public sealed record PlanSelection(string IdentityKey, string ComponentType, IReadOnlyList<string> RequirementIds);

public sealed record AssessmentPlan(string PlanId, string SystemName, IReadOnlyList<PlanSelection> Selections);

/// <summary>Maps a reconciled component to its HDF component type.</summary>
public static class ComponentTypes
{
    public static string Of(ReconciledComponent component) => component.Kind.ToLowerInvariant() switch
    {
        "account" => "cloudAccount",
        "database" => "database",
        "domain" => "network",
        "package" => "artifact",
        "container" => "containerImage",
        "repository" => "repository",
        _ => "host",
    };
}

/// <summary>Builds a validated HDF System document from a reconciled inventory.</summary>
public static class HdfSystemBuilder
{
    public static HdfValidationResult Build(ReconciledInventory inventory, Configuration configuration, out string json)
    {
        var components = new JsonArray();
        foreach (var component in inventory.Components)
        {
            components.Add(new JsonObject
            {
                ["componentId"] = Guid.NewGuid().ToString(),
                ["name"] = component.Name,
                ["type"] = ComponentTypes.Of(component),
                ["description"] = string.Join(" ", new[] { component.Address, component.Port?.ToString(), component.Service }
                    .Where(part => part is not null)),
            });
        }

        json = new JsonObject
        {
            ["name"] = configuration.Organisation.Name,
            ["components"] = components,
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        return HdfValidator.Validate(HdfDocumentType.System, json);
    }
}

/// <summary>Selects baseline requirements applicable to each reconciled component.</summary>
public static class PlanSelector
{
    public static AssessmentPlan Select(ReconciledInventory inventory, string baselineJson)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(baselineJson);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("The baseline is not valid JSON.", nameof(baselineJson), ex);
        }

        var requirements = document.RootElement.GetProperty("requirements").EnumerateArray().Select(r => new
        {
            Id = r.GetProperty("id").GetString() ?? string.Empty,
            AppliesTo = r.TryGetProperty("tags", out var tags) && tags.TryGetProperty("componentTypes", out var types)
                && types.ValueKind == JsonValueKind.Array
                ? types.EnumerateArray().Select(e => e.GetString()).Where(s => s is not null).Cast<string>().ToArray()
                : Array.Empty<string>(),
        }).ToArray();

        var selections = inventory.Components.Select(component =>
        {
            var type = ComponentTypes.Of(component);
            return new PlanSelection(component.IdentityKey, type,
                requirements.Where(r => r.AppliesTo.Length == 0 || r.AppliesTo.Contains(type, StringComparer.Ordinal))
                    .Select(r => r.Id).ToArray());
        }).ToArray();
        return new AssessmentPlan(Guid.NewGuid().ToString(), string.Empty, selections);
    }

    /// <summary>Builds a validated HDF Plan document naming the baseline for each selection.</summary>
    public static HdfValidationResult Build(AssessmentPlan plan, string baselineRef, out string json)
    {
        json = new JsonObject
        {
            ["name"] = $"Assessment plan {plan.PlanId}",
            ["assessments"] = new JsonArray(plan.Selections.Select(s => (JsonNode)new JsonObject
            {
                ["baselineRef"] = baselineRef,
                ["description"] = $"Assess {s.IdentityKey} ({s.ComponentType}) against {s.RequirementIds.Count} requirements.",
            }).ToArray()),
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        return HdfValidator.Validate(HdfDocumentType.Plan, json);
    }
}
