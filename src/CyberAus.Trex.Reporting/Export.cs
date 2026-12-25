using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using CyberAus.Trex.Hdf;

namespace CyberAus.Trex.Reporting;

public enum ReportFormat { HdfJson, Html, Csv, Pdf, RemediationCsv }

public sealed record ExportRequest(ReportFormat Format, bool IncludeEvidence = false);

public sealed record ExportResult(bool Supported, byte[]? Content, string? ContentType, string? Error);

/// <summary>Generates report exports from one selected run's stored documents. HDF JSON is
/// the source of truth; the other formats are presentations of the same projection.</summary>
public sealed class ReportGenerator
{
    private readonly IRunDocumentStore _store;
    private readonly ComparisonService _comparison;

    public ReportGenerator(IRunDocumentStore store, ComparisonService comparison)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
    }

    public async Task<ExportResult> GenerateAsync(string runId, ExportRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var bundle = await _store.FindAsync(runId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"No run document exists for {runId}.");
        if (request.IncludeEvidence && request.Format is ReportFormat.Pdf or ReportFormat.RemediationCsv)
        {
            return new ExportResult(false, null, null,
                $"Evidence cannot be embedded in a {request.Format} export.");
        }

        var document = RunDocument.Load(bundle.BaselineJson, bundle.SystemJson, bundle.PlanJson, bundle.ResultsJson);
        return request.Format switch
        {
            ReportFormat.HdfJson => new ExportResult(true, Encoding.UTF8.GetBytes(bundle.ResultsJson), "application/json", null),
            ReportFormat.Html => new ExportResult(true, Encoding.UTF8.GetBytes(HtmlWriter.Write(document, request.IncludeEvidence)), "text/html", null),
            ReportFormat.Csv => new ExportResult(true, Encoding.UTF8.GetBytes(CsvWriter.Write(document, request.IncludeEvidence)), "text/csv", null),
            ReportFormat.RemediationCsv => new ExportResult(true, Encoding.UTF8.GetBytes(CsvWriter.Remediation(document)), "text/csv", null),
            ReportFormat.Pdf => new ExportResult(true, PdfWriter.Write(document), "application/pdf", null),
            _ => new ExportResult(false, null, null, $"Unsupported format {request.Format}."),
        };
    }
}

internal static class HtmlWriter
{
    public static string Write(RunDocument document, bool includeEvidence)
    {
        var summary = SummaryProjection.Project(document);
        var coverage = CoverageProjection.Project(document);
        var actions = CorrectiveActionsProjection.Project(document);
        var findings = FindingFlattener.Flatten(document).Where(f => f.Status == "failed").ToArray();
        var builder = new StringBuilder();
        builder.AppendLine("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Trex report</title></head><body>");
        builder.AppendLine($"<h1>Assessment {Escape(document.RunId)}</h1>");
        builder.AppendLine($"<p>Failed results: {summary.FailedResults}. Passed results: {summary.PassedResults}.</p>");
        builder.AppendLine("<h2>Coverage</h2><ul>");
        foreach (var item in coverage)
        {
            builder.AppendLine($"<li>{Escape(item.BaselineRef)}: {item.Status}</li>");
        }

        builder.AppendLine("</ul><h2>Corrective actions</h2><ul>");
        foreach (var action in actions)
        {
            builder.AppendLine($"<li>{Escape(action.ActionKey)}: {action.Findings.Count} findings on {action.DistinctAssetCount} assets, max severity {Escape(action.MaxSeverity)}</li>");
        }

        builder.AppendLine("</ul><h2>Findings</h2><ul>");
        foreach (var finding in findings)
        {
            builder.AppendLine($"<li>{Escape(finding.RequirementId)} ({Escape(finding.Severity)}) on {Escape(finding.ComponentName)}: {Escape(finding.Description)}</li>");
        }

        builder.AppendLine("</ul>");
        if (includeEvidence)
        {
            builder.AppendLine("<h2>Evidence</h2><ul>");
            foreach (var finding in findings)
            {
                builder.AppendLine($"<li>{Escape(finding.RequirementId)} evidence: {Escape(finding.CodeDesc)}</li>");
            }

            builder.AppendLine("</ul>");
        }

        builder.AppendLine("</body></html>");
        return builder.ToString();
    }

    internal static string Escape(string text) => text
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal);
}

internal static class CsvWriter
{
    private static string Field(string value) => value.ContainsAny(',', '"', '\n') ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : value;

    public static string Write(RunDocument document, bool includeEvidence)
    {
        var lines = new List<string> { includeEvidence ? "requirementId,severity,status,component,description,evidence" : "requirementId,severity,status,component,description" };
        foreach (var finding in FindingFlattener.Flatten(document).Where(f => f.Status == "failed"))
        {
            var row = new[] { finding.RequirementId, finding.Severity, finding.Status, finding.ComponentName, finding.Description };
            if (includeEvidence)
            {
                row = row.Append(finding.CodeDesc).ToArray();
            }

            lines.Add(string.Join(",", row.Select(Field)));
        }

        return string.Join("\n", lines) + "\n";
    }

    public static string Remediation(RunDocument document)
    {
        var lines = new List<string> { "action,findings,distinctAssets,maxSeverity,guidanceMissing,steps" };
        foreach (var action in CorrectiveActionsProjection.Project(document))
        {
            lines.Add(string.Join(",", new[]
            {
                Field(action.ActionKey), action.Findings.Count.ToString(), action.DistinctAssetCount.ToString(),
                Field(action.MaxSeverity), action.GuidanceMissing.ToString(), Field(string.Join("; ", action.Steps)),
            }));
        }

        return string.Join("\n", lines) + "\n";
    }
}

internal static class PdfWriter
{
    /// <summary>A minimal single-font PDF 1.4 with one page per ~40 text lines. Presentation
    /// only: the HDF JSON export carries the authoritative data.</summary>
    public static byte[] Write(RunDocument document)
    {
        var summary = SummaryProjection.Project(document);
        var lines = new List<string>
        {
            $"Trex assessment {document.RunId}",
            $"Failed results: {summary.FailedResults}. Passed results: {summary.PassedResults}.",
            string.Empty,
        };
        foreach (var finding in FindingFlattener.Flatten(document).Where(f => f.Status == "failed"))
        {
            lines.Add($"{finding.RequirementId} ({finding.Severity}) on {finding.ComponentName}: {finding.Description}");
        }

        var pages = lines.Chunk(40).ToArray();
        var objects = new List<byte[]>();
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
        var pageIds = Enumerable.Range(3, pages.Length * 2).Where(i => i % 2 == 1).ToArray();
        objects.Add(Encoding.ASCII.GetBytes(
            $"<< /Type /Pages /Kids [{string.Join(" ", pageIds.Select(id => $"{id} 0 R"))}] /Count {pages.Length} >>"));
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
        for (var p = 0; p < pages.Length; p++)
        {
            var content = new StringBuilder("BT /F1 12 Tf 50 780 Td 14 TL\n");
            foreach (var line in pages[p])
            {
                content.Append($"({Escape(line)}) Tj T*\n");
            }

            content.Append("ET");
            var stream = Encoding.ASCII.GetBytes(content.ToString());
            var pageId = objects.Count + 1;
            objects.Add(Encoding.ASCII.GetBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >> /Contents {pageId + 1} 0 R >>"));
            objects.Add(Encoding.ASCII.GetBytes($"<< /Length {stream.Length} >>\nstream\n{content}endstream"));
        }

        var output = new MemoryStream();
        void WriteBytes(byte[] bytes) => output.Write(bytes, 0, bytes.Length);
        WriteBytes(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            WriteBytes(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n"));
            WriteBytes(objects[i]);
            WriteBytes(Encoding.ASCII.GetBytes("\nendobj\n"));
        }

        var xrefPosition = output.Position;
        WriteBytes(Encoding.ASCII.GetBytes($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets)
        {
            WriteBytes(Encoding.ASCII.GetBytes($"{offset:0000000000} 00000 n \n"));
        }

        WriteBytes(Encoding.ASCII.GetBytes(
            $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPosition}\n%%EOF"));
        return output.ToArray();
    }

    private static string Escape(string text) => text
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("(", "\\(", StringComparison.Ordinal)
        .Replace(")", "\\)", StringComparison.Ordinal)
        .Where(c => c is >= ' ' and <= '~').Aggregate(string.Empty, (a, c) => a + c);
}

/// <summary>
/// Converts HDF 3.9.0 results to the legacy <c>profiles/controls</c> shape that Heimdall
/// Lite 2.15.0's intake accepts (201 evidence: 3.9.0 documents are rejected as "no
/// fingerprints matched"). The conversion is lossy by design; HDF 3.9.0 remains authoritative.
/// </summary>
public static class HeimdallExportConverter
{
    public static string Convert(string resultsJson)
    {
        using var document = JsonDocument.Parse(resultsJson);
        if (!HdfValidator.Validate(HdfDocumentType.Results, resultsJson).IsValid)
        {
            throw new InvalidDataException("The results document is not valid HDF 3.9.0.");
        }
        var profiles = new JsonArray();
        foreach (var baseline in document.RootElement.GetProperty("baselines").EnumerateArray())
        {
            var controls = new JsonArray();
            foreach (var requirement in baseline.GetProperty("requirements").EnumerateArray())
            {
                var results = new JsonArray();
                foreach (var result in requirement.TryGetProperty("results", out var resultArray)
                             && resultArray.ValueKind == JsonValueKind.Array ? resultArray.EnumerateArray() : Enumerable.Empty<JsonElement>())
                {
                    // Heimdall's parser reads snake_case result fields (as SAF emits them).
                    results.Add(new JsonObject
                    {
                        ["status"] = result.GetProperty("status").GetString(),
                        ["code_desc"] = result.TryGetProperty("codeDesc", out var code) ? code.GetString() : string.Empty,
                        ["start_time"] = result.TryGetProperty("startTime", out var started) ? started.GetString() : string.Empty,
                    });
                }

                var description = string.Empty;
                if (requirement.TryGetProperty("descriptions", out var descriptions)
                    && descriptions.ValueKind == JsonValueKind.Array)
                {
                    foreach (var entry in descriptions.EnumerateArray())
                    {
                        if (entry.TryGetProperty("label", out var label) && label.GetString() == "default")
                        {
                            description = entry.TryGetProperty("data", out var data) ? data.GetString() ?? string.Empty : string.Empty;
                            break;
                        }
                    }
                }
                controls.Add(new JsonObject
                {
                    ["id"] = requirement.GetProperty("id").GetString(),
                    ["title"] = description.Length > 0 ? description : requirement.GetProperty("id").GetString(),
                    ["desc"] = description,
                    ["impact"] = requirement.TryGetProperty("impact", out var impact) ? impact.GetDouble() : 0,
                    ["tags"] = requirement.TryGetProperty("tags", out var tags) ? JsonNode.Parse(tags.GetRawText()) : new JsonObject(),
                    ["refs"] = new JsonArray(),
                    ["code"] = string.Empty,
                    ["source_location"] = new JsonObject(),
                    ["results"] = results,
                });
            }

            profiles.Add(new JsonObject
            {
                ["name"] = baseline.GetProperty("name").GetString(),
                ["version"] = "1.0.0",
                ["title"] = baseline.GetProperty("name").GetString(),
                ["supports"] = new JsonArray(),
                ["attributes"] = new JsonArray(),
                ["groups"] = new JsonArray(),
                ["status"] = "loaded",
                ["sha256"] = System.Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(baseline.GetRawText()))).ToLowerInvariant(),
                ["controls"] = controls,
            });
        }

        var legacy = new JsonObject
        {
            ["platform"] = new JsonObject { ["name"] = "Trex", ["release"] = "1.0.0" },
            ["version"] = "1.0.0",
            ["statistics"] = new JsonObject(),
            ["profiles"] = profiles,
        };
        return legacy.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }
}
