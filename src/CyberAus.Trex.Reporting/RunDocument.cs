using System.Text.Json;
using CyberAus.Trex;
using CyberAus.Trex.Hdf;

namespace CyberAus.Trex.Reporting;

/// <summary>A selected run's validated HDF inputs: baseline, system, plan and results.</summary>
public sealed record RunDocument(
    string RunId,
    JsonElement Baseline,
    JsonElement System,
    JsonElement Plan,
    JsonElement Results)
{
    public static RunDocument Load(string baselineJson, string systemJson, string planJson, string resultsJson)
    {
        var parsed = new[]
        {
            (HdfDocumentType.Baseline, baselineJson),
            (HdfDocumentType.System, systemJson),
            (HdfDocumentType.Plan, planJson),
            (HdfDocumentType.Results, resultsJson),
        };
        var elements = new List<JsonElement>();
        foreach (var (type, json) in parsed)
        {
            var validation = HdfValidator.Validate(type, json);
            if (!validation.IsValid)
            {
                throw new InvalidDataException(
                    $"The {type} document is not valid HDF: {string.Join("; ", validation.Errors.Take(3))}");
            }

            elements.Add(JsonDocument.Parse(json).RootElement.Clone());
        }

        var runId = elements[3].TryGetProperty("id", out var id) ? id.GetString() ?? string.Empty : string.Empty;
        return new RunDocument(runId, elements[0], elements[1], elements[2], elements[3]);
    }

    public IReadOnlyList<JsonElement> Components =>
        System.TryGetProperty("components", out var components) && components.ValueKind == JsonValueKind.Array
            ? components.EnumerateArray().ToArray() : Array.Empty<JsonElement>();

    public IReadOnlyList<JsonElement> Requirements =>
        Baseline.TryGetProperty("requirements", out var requirements) && requirements.ValueKind == JsonValueKind.Array
            ? requirements.EnumerateArray().ToArray() : Array.Empty<JsonElement>();

    public IReadOnlyList<JsonElement> PlanAssessments =>
        Plan.TryGetProperty("assessments", out var assessments) && assessments.ValueKind == JsonValueKind.Array
            ? assessments.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
}

public sealed record ReportSummary(int FailedResults, int PassedResults, IReadOnlyDictionary<string, int> SeverityCounts);

/// <summary>Counts results and failed results by severity. Passed and failed are always
/// counted separately; an unevaluated requirement contributes to neither.</summary>
public static class SummaryProjection
{
    public static ReportSummary Project(RunDocument document)
    {
        var failed = 0;
        var passed = 0;
        var severityCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var baseline in ResultsBaselines(document))
        {
            foreach (var requirement in baseline.GetProperty("requirements").EnumerateArray())
            {
                var severity = requirement.TryGetProperty("severity", out var s) ? s.GetString() : "informational";
                foreach (var result in requirement.GetProperty("results").EnumerateArray())
                {
                    switch (result.GetProperty("status").GetString())
                    {
                        case "failed":
                            failed++;
                            severityCounts[severity] = severityCounts.GetValueOrDefault(severity) + 1;
                            break;
                        case "passed":
                            passed++;
                            break;
                    }
                }
            }
        }

        return new ReportSummary(failed, passed, severityCounts);
    }

    internal static IEnumerable<JsonElement> ResultsBaselines(RunDocument document) =>
        document.Results.TryGetProperty("baselines", out var baselines) && baselines.ValueKind == JsonValueKind.Array
            ? baselines.EnumerateArray() : Enumerable.Empty<JsonElement>();
}

public sealed record CoverageItem(string BaselineRef, CoverageStatus Status);

/// <summary>Expected coverage comes from the plan; actual coverage from the results. A plan
/// assessment with no results baseline is None (unknown), never Complete.</summary>
public static class CoverageProjection
{
    public static IReadOnlyList<CoverageItem> Project(RunDocument document)
    {
        var resultBaselines = SummaryProjection.ResultsBaselines(document)
            .ToDictionary(b => b.GetProperty("name").GetString() ?? string.Empty, StringComparer.Ordinal);
        var items = new List<CoverageItem>();
        foreach (var assessment in document.PlanAssessments)
        {
            var reference = assessment.TryGetProperty("baselineRef", out var r) ? r.GetString() ?? string.Empty : string.Empty;
            var name = reference.TrimStart('#');
            if (!resultBaselines.TryGetValue(name, out var resultsBaseline))
            {
                items.Add(new CoverageItem(reference, CoverageStatus.None));
                continue;
            }

            var evaluated = resultsBaseline.GetProperty("requirements")
                .EnumerateArray().Select(r => r.GetProperty("id").GetString()).Where(id => id is not null).ToHashSet(StringComparer.Ordinal);
            // A results baseline is complete when every requirement the baseline declares
            // was evaluated; missing any declared requirement makes it partial.
            var declared = document.Requirements.Select(r => r.GetProperty("id").GetString()).Where(id => id is not null).Cast<string>().ToHashSet(StringComparer.Ordinal);
            items.Add(new CoverageItem(reference, evaluated.IsSupersetOf(declared) ? CoverageStatus.Complete : CoverageStatus.Partial));
        }

        return items;
    }
}
