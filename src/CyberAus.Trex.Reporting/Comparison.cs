using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CyberAus.Trex.Hdf;

namespace CyberAus.Trex.Reporting;

public enum ChangeState { New, Absent, Updated, Fixed, Regressed, Unchanged }

public sealed record RequirementChange(string RequirementId, string ResourceId, ChangeState State);

public sealed record ComparisonSummary(int Fixed, int Regressed, int New, int Absent, int Unchanged, int Updated);

public sealed record ComparisonReport(
    IReadOnlyList<RequirementChange> Changes,
    ComparisonSummary Summary,
    string ComparisonJson,
    IReadOnlyList<string> ChangeEvents);

/// <summary>
/// Compares two runs per (requirement, resource). A requirement absent from the later run is
/// Absent, never Fixed: missing coverage cannot establish a fix. Emits a validated HDF
/// Comparison and one validated change event per non-unchanged change; inputs are never mutated.
/// </summary>
public sealed class ComparisonService
{
    private sealed record Observed(string RequirementId, string ResourceId, string Status, double Impact, string Description, JsonElement Requirement, string Baseline);

    public ComparisonReport Compare(RunDocument before, RunDocument after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var beforeMap = Observe(before);
        var afterMap = Observe(after);
        var keys = beforeMap.Keys.Union(afterMap.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var changes = new List<RequirementChange>();
        var diffs = new List<JsonObject>();
        var events = new List<string>();
        var sequence = 0;
        foreach (var key in keys)
        {
            var (requirementId, resourceId) = (key.Split('@', 2)[0], key.Split('@', 2)[1]);
            var hasBefore = beforeMap.TryGetValue(key, out var old);
            var hasAfter = afterMap.TryGetValue(key, out var current);
            var state = !hasBefore ? ChangeState.New
                : !hasAfter ? ChangeState.Absent
                : old!.Status == "failed" && current!.Status == "passed" ? ChangeState.Fixed
                : old!.Status == "passed" && current!.Status == "failed" ? ChangeState.Regressed
                : old!.Impact != current!.Impact || old.Description != current.Description ? ChangeState.Updated
                : ChangeState.Unchanged;
            changes.Add(new RequirementChange(requirementId, resourceId, state));
            if (state == ChangeState.Unchanged)
            {
                continue;
            }

            diffs.Add(new JsonObject
            {
                ["id"] = key,
                ["state"] = StateName(state),
                ["changeReasons"] = StringArray(state switch
                {
                    ChangeState.New or ChangeState.Absent => Array.Empty<string>(),
                    ChangeState.Fixed or ChangeState.Regressed => new[] { "resultChanged" },
                    _ => new[] { "impactChanged" },
                }),
                ["before"] = hasBefore ? JsonNode.Parse(old!.Requirement.GetRawText()) : null,
                ["after"] = hasAfter ? JsonNode.Parse(current!.Requirement.GetRawText()) : null,
                ["fieldChanges"] = new JsonArray(),
                ["newEffectiveStatus"] = hasAfter ? current!.Status : "notApplicable",
                ["title"] = hasAfter ? current!.Description : old?.Description ?? requirementId,
                ["baseline"] = hasAfter ? current!.Baseline : old?.Baseline ?? string.Empty,
            });
            events.Add(ChangeEvent(++sequence, requirementId, resourceId, state, hasBefore ? old : null, hasAfter ? current : null, after));
        }

        var summary = new ComparisonSummary(
            changes.Count(c => c.State == ChangeState.Fixed),
            changes.Count(c => c.State == ChangeState.Regressed),
            changes.Count(c => c.State == ChangeState.New),
            changes.Count(c => c.State == ChangeState.Absent),
            changes.Count(c => c.State == ChangeState.Unchanged),
            changes.Count(c => c.State == ChangeState.Updated));
        var comparison = new JsonObject
        {
            ["formatVersion"] = "1.0.0",
            ["comparisonMode"] = "temporal",
            ["sources"] = new JsonArray(
                new JsonObject { ["role"] = "old", ["label"] = before.RunId },
                new JsonObject { ["role"] = "new", ["label"] = after.RunId }),
            ["summary"] = new JsonObject
            {
                ["fixed"] = summary.Fixed, ["regressed"] = summary.Regressed, ["new"] = summary.New,
                ["absent"] = summary.Absent, ["unchanged"] = summary.Unchanged, ["updated"] = summary.Updated,
                ["total"] = changes.Count,
                ["matchedCount"] = changes.Count(c => c.State is not (ChangeState.New or ChangeState.Absent)),
                ["unmatchedOldCount"] = summary.Absent, ["unmatchedNewCount"] = summary.New,
            },
            ["requirementDiffs"] = new JsonArray(diffs.ToArray()),
        };
        var comparisonJson = comparison.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        RequireValid(HdfDocumentType.Comparison, comparisonJson);
        foreach (var changeEvent in events)
        {
            RequireValid(HdfDocumentType.RequirementChangeEvent, changeEvent);
        }

        return new ComparisonReport(changes, summary, comparisonJson, events);
    }

    private static string StateName(ChangeState state) => state.ToString().ToLowerInvariant();

    private static JsonArray StringArray(IEnumerable<string> values) =>
        new(values.Select(value => JsonSerializer.SerializeToNode(value)).ToArray());

    private static string ChangeEvent(int sequence, string requirementId, string resourceId, ChangeState state,
        Observed? old, Observed? current, RunDocument after)
    {
        var timestamp = after.Results.TryGetProperty("timestamp", out var t) ? t.GetString() ?? "2026-12-25T09:00:00Z" : "2026-12-25T09:00:00Z";
        var eventJson = new JsonObject
        {
            ["eventId"] = Guid.NewGuid().ToString(),
            ["source"] = "trex://comparison",
            ["sequence"] = sequence,
            ["systemRef"] = "#system",
            ["componentId"] = resourceId,
            ["timestamp"] = timestamp,
            ["schemaRef"] = "https://mitre.github.io/hdf-libs/schemas/hdf-requirement-change-event/v3.9.0",
            ["priorChecksum"] = new JsonObject
            {
                ["algorithm"] = "sha256",
                ["value"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(old?.Requirement.GetRawText() ?? "none"))).ToLowerInvariant(),
            },
            ["requirementId"] = requirementId,
            ["state"] = StateName(state),
            ["changeReasons"] = StringArray(state switch
            {
                ChangeState.New or ChangeState.Absent => Array.Empty<string>(),
                ChangeState.Fixed or ChangeState.Regressed => new[] { "resultChanged" },
                _ => new[] { "impactChanged" },
            }),
            ["before"] = old is null ? null : new JsonObject
            {
                ["effectiveStatus"] = old.Status,
                ["effectiveImpact"] = old.Impact,
            },
            ["after"] = current is null ? null : new JsonArray(EffectiveRequirement(current)),
        };
        return eventJson.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static Dictionary<string, Observed> Observe(RunDocument document)
    {
        var observed = new Dictionary<string, Observed>(StringComparer.Ordinal);
        foreach (var baseline in document.Results.TryGetProperty("baselines", out var baselines)
                     && baselines.ValueKind == JsonValueKind.Array ? baselines.EnumerateArray() : Enumerable.Empty<JsonElement>())
        {
            var baselineName = baseline.TryGetProperty("name", out var bn) ? bn.GetString() ?? string.Empty : string.Empty;
            foreach (var requirement in baseline.GetProperty("requirements").EnumerateArray())
            {
                var id = requirement.GetProperty("id").GetString() ?? string.Empty;
                var impact = requirement.TryGetProperty("impact", out var i) && i.TryGetDouble(out var d) ? d : 0;
                var description = DefaultDescription(requirement);

                static string DefaultDescription(JsonElement requirement)
                {
                    if (!requirement.TryGetProperty("descriptions", out var descriptions)
                        || descriptions.ValueKind != JsonValueKind.Array)
                    {
                        return string.Empty;
                    }

                    foreach (var entry in descriptions.EnumerateArray())
                    {
                        if (entry.TryGetProperty("label", out var label) && label.GetString() == "default")
                        {
                            return entry.TryGetProperty("data", out var data) ? data.GetString() ?? string.Empty : string.Empty;
                        }
                    }

                    return string.Empty;
                }
                foreach (var group in requirement.GetProperty("results").EnumerateArray()
                             .GroupBy(r => r.TryGetProperty("resourceId", out var rid) ? rid.GetString() ?? string.Empty : string.Empty, StringComparer.Ordinal))
                {
                    var status = group.Any(r => r.GetProperty("status").GetString() == "failed") ? "failed" : "passed";
                    observed[$"{id}@{group.Key}"] = new Observed(id, group.Key, status, impact, description, requirement.Clone(), baselineName);
                }
            }
        }

        return observed;
    }

    private static JsonObject EffectiveRequirement(Observed observed)
    {
        var requirement = JsonNode.Parse(observed.Requirement.GetRawText())!.AsObject();
        requirement["title"] = observed.Description;
        requirement["effectiveChecksum"] = new JsonObject
        {
            ["algorithm"] = "sha256",
            ["value"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(observed.Requirement.GetRawText()))).ToLowerInvariant(),
        };
        return requirement;
    }

    private static void RequireValid(HdfDocumentType type, string json)
    {
        var validation = HdfValidator.Validate(type, json);
        if (!validation.IsValid)
        {
            throw new InvalidDataException(
                $"Generated {type} document is not valid HDF: {string.Join("; ", validation.Errors.Take(3))}");
        }
    }
}
