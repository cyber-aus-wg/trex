using System.Text.Json;

namespace CyberAus.Trex.Reporting;

public sealed record Finding(
    string RequirementId, string Severity, string Status, string ResourceId, string ComponentName,
    string Description, string CodeDesc, string RunId);

public sealed record CorrectiveAction(
    string ActionKey, string Title, IReadOnlyList<Finding> Findings, int DistinctAssetCount,
    string MaxSeverity, bool GuidanceMissing, IReadOnlyList<string> Steps);

public sealed record FindingPage(IReadOnlyList<Finding> Items, int Total, int Page, int PageSize);

internal static class FindingFlattener
{
    public static IEnumerable<Finding> Flatten(RunDocument document)
    {
        var componentNames = document.Components.ToDictionary(
            c => c.GetProperty("componentId").GetString() ?? string.Empty,
            c => c.GetProperty("name").GetString() ?? string.Empty, StringComparer.Ordinal);
        foreach (var baseline in document.Results.TryGetProperty("baselines", out var baselines)
                     && baselines.ValueKind == JsonValueKind.Array ? baselines.EnumerateArray() : Enumerable.Empty<JsonElement>())
        {
            foreach (var requirement in baseline.GetProperty("requirements").EnumerateArray())
            {
                var severity = requirement.TryGetProperty("severity", out var s) ? s.GetString() ?? "informational" : "informational";
                var description = DefaultDescription(requirement) ?? requirement.GetProperty("id").GetString() ?? string.Empty;

                static string? DefaultDescription(JsonElement requirement)
                {
                    if (!requirement.TryGetProperty("descriptions", out var descriptions)
                        || descriptions.ValueKind != JsonValueKind.Array)
                    {
                        return null;
                    }

                    foreach (var entry in descriptions.EnumerateArray())
                    {
                        if (entry.TryGetProperty("label", out var label) && label.GetString() == "default")
                        {
                            return entry.TryGetProperty("data", out var data) ? data.GetString() : null;
                        }
                    }

                    return null;
                }
                foreach (var result in requirement.GetProperty("results").EnumerateArray())
                {
                    var resourceId = result.TryGetProperty("resourceId", out var r) ? r.GetString() ?? string.Empty : string.Empty;
                    yield return new Finding(
                        requirement.GetProperty("id").GetString() ?? string.Empty,
                        severity,
                        result.GetProperty("status").GetString() ?? string.Empty,
                        resourceId,
                        componentNames.GetValueOrDefault(resourceId, resourceId),
                        description,
                        result.GetProperty("codeDesc").GetString() ?? string.Empty,
                        document.RunId);
                }
            }
        }
    }

    public static JsonElement? BaselineRequirement(RunDocument document, string requirementId) =>
        document.Requirements.FirstOrDefault(r => r.GetProperty("id").GetString() == requirementId);
}

/// <summary>Findings with severity, category and search filters, plus paging. Filtering never
/// changes the underlying totals: <c>Total</c> always counts the filtered set.</summary>
public static class FindingsProjection
{
    public static FindingPage Query(RunDocument document, string? severity = null, string? category = null,
        string? search = null, int page = 1, int pageSize = 20)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        var filtered = FindingFlattener.Flatten(document).Where(f => f.Status == "failed")
            .Where(f => severity is null || string.Equals(f.Severity, severity, StringComparison.OrdinalIgnoreCase))
            .Where(f => category is null || CategoryOf(document, f.RequirementId) == category)
            .Where(f => search is null || f.RequirementId.Contains(search, StringComparison.OrdinalIgnoreCase)
                || f.Description.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return new FindingPage(filtered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(), filtered.Length, page, pageSize);
    }

    internal static string? CategoryOf(RunDocument document, string requirementId) =>
        FindingFlattener.BaselineRequirement(document, requirementId)?.TryGetProperty("tags", out var tags) == true
            && tags.TryGetProperty("category", out var category) ? category.GetString() : null;
}

/// <summary>Groups failed findings by the corrective guidance recorded on their baseline
/// requirement. Action, finding and distinct-asset counts stay separate; guidance that was
/// never recorded is flagged, not invented.</summary>
public static class CorrectiveActionsProjection
{
    private static readonly IReadOnlyDictionary<string, int> SeverityRank = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["critical"] = 4, ["high"] = 3, ["medium"] = 2, ["low"] = 1, ["informational"] = 0,
    };

    public static IReadOnlyList<CorrectiveAction> Project(RunDocument document)
    {
        return FindingFlattener.Flatten(document).Where(f => f.Status == "failed")
            .GroupBy(f => ActionKeyOf(document, f.RequirementId), StringComparer.Ordinal)
            .Select(group =>
            {
                var findings = group.ToArray();
                var steps = group.Select(f => FindingFlattener.BaselineRequirement(document, f.RequirementId))
                    .Where(r => r.HasValue).SelectMany(r => r.Value.GetProperty("descriptions").EnumerateArray()
                        .Where(d => d.TryGetProperty("label", out var l) && l.GetString() == "fix")
                        .Select(d => d.GetProperty("data").GetString() ?? string.Empty))
                    .Where(s => s.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
                return new CorrectiveAction(
                    group.Key,
                    findings[0].Description,
                    findings,
                    findings.Select(f => f.ResourceId).Distinct(StringComparer.Ordinal).Count(),
                    findings.OrderByDescending(f => SeverityRank.GetValueOrDefault(f.Severity)).First().Severity,
                    steps.Length == 0,
                    steps);
            }).ToArray();
    }

    private static string ActionKeyOf(RunDocument document, string requirementId)
    {
        var requirement = FindingFlattener.BaselineRequirement(document, requirementId);
        return requirement?.TryGetProperty("tags", out var tags) == true && tags.TryGetProperty("action", out var action)
            ? action.GetString() ?? requirementId : requirementId;
    }
}
