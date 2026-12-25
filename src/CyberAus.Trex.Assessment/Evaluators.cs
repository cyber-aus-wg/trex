using System.Text.Json;
using CyberAus.Trex.Toolchain;

namespace CyberAus.Trex.Assessment;

public enum AreaStatus { Passed, Failed, Limitation, Inconclusive }

/// <summary>One area's outcome for one component. Limitation means evidence was missing or
/// limited; it is never a pass.</summary>
public sealed record AreaOutcome(
    string Area, string IdentityKey, AreaStatus Status,
    IReadOnlyList<string> RequirementIds, string? EvidenceReference, string Detail);

public interface IAreaEvaluator
{
    string Area { get; }
    AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool);
}

internal static class Evidence
{
    public static bool TryJson(string text, out JsonElement root)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            root = document.RootElement.Clone();
            return true;
        }
        catch (JsonException)
        {
            root = default;
            return false;
        }
    }

    public static AreaOutcome Limitation(string area, ReconciledComponent component, string detail) =>
        new(area, component.IdentityKey, AreaStatus.Limitation, Array.Empty<string>(), null, detail);

    public static AreaOutcome Inconclusive(string area, ReconciledComponent component, string detail) =>
        new(area, component.IdentityKey, AreaStatus.Inconclusive, Array.Empty<string>(), null, detail);

    /// <summary>Convert native evidence and count failed requirements; null when conversion fails.</summary>
    public static (int Failed, IReadOnlyList<string> RequirementIds)? Converted(IToolAdapter adapter, string native, string runId)
    {
        var conversion = adapter.Convert(native, runId);
        if (!conversion.Succeeded || conversion.HdfJson is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(conversion.HdfJson);
        var requirements = new List<string>();
        var failed = 0;
        foreach (var requirement in document.RootElement.GetProperty("baselines")[0].GetProperty("requirements").EnumerateArray())
        {
            var id = requirement.GetProperty("id").GetString() ?? string.Empty;
            requirements.Add(id);
            if (requirement.GetProperty("results")[0].GetProperty("status").GetString() == "failed")
            {
                failed++;
            }
        }

        return (failed, requirements);
    }
}

public sealed class InfrastructureEvaluator : IAreaEvaluator
{
    public string Area => "infrastructure";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("naabu", out var native) && !evidenceByTool.TryGetValue("nmap", out native))
        {
            return Evidence.Limitation(Area, component, "No port-scan evidence was supplied for this component.");
        }

        var adapter = evidenceByTool.ContainsKey("naabu") ? (IToolAdapter)new NaabuAdapter() : new NmapXmlAdapter();
        var converted = Evidence.Converted(adapter, native, component.IdentityKey);
        if (converted is null)
        {
            return Evidence.Inconclusive(Area, component, "Port-scan evidence could not be converted.");
        }

        return converted.Value.Failed > 0
            ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, converted.Value.RequirementIds, null,
                $"{converted.Value.Failed} open port(s) observed: {string.Join(", ", converted.Value.RequirementIds)}.")
            : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, converted.Value.RequirementIds, null,
                "No open ports observed.");
    }
}

public sealed class WebEvaluator : IAreaEvaluator
{
    public string Area => "web";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("http-observation", out var native))
        {
            return Evidence.Limitation(Area, component, "No HTTP observation was supplied for this component.");
        }

        if (!Evidence.TryJson(native, out var observation))
        {
            return Evidence.Inconclusive(Area, component, "HTTP observation is not valid JSON.");
        }

        var url = observation.GetProperty("url").GetString() ?? string.Empty;
        var headers = observation.TryGetProperty("headers", out var h) ? h.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? string.Empty) : new Dictionary<string, string>();
        var problems = new List<string>();
        if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add("served over http, not https");
        }

        if (!headers.ContainsKey("strict-transport-security"))
        {
            problems.Add("no strict-transport-security header");
        }

        return problems.Count > 0
            ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, Array.Empty<string>(), null, string.Join("; ", problems) + ".")
            : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, Array.Empty<string>(), null, "HTTPS with HSTS and security headers observed.");
    }
}

public sealed class EmailEvaluator : IAreaEvaluator
{
    public string Area => "email";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("checkdmarc", out var native))
        {
            return Evidence.Limitation(Area, component, "No DNS evidence was supplied for this domain.");
        }

        if (!Evidence.TryJson(native, out var record))
        {
            return Evidence.Inconclusive(Area, component, "DNS evidence is not valid JSON.");
        }

        var spf = record.TryGetProperty("spf", out var s) ? s.GetString() : null;
        var dkim = record.TryGetProperty("dkim", out var d) ? d.GetString() : null;
        var dmarc = record.TryGetProperty("dmarc", out var m) ? m.GetString() : null;
        return spf == "pass" && dkim == "present" && dmarc is not null && dmarc.StartsWith("p=", StringComparison.Ordinal)
            ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, Array.Empty<string>(), null, "SPF, DKIM and DMARC present.")
            : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, Array.Empty<string>(), null,
                $"Incomplete email authentication: spf={spf ?? "absent"}, dkim={dkim ?? "absent"}, dmarc={dmarc ?? "absent"}.");
    }
}

public sealed class CloudEvaluator : IAreaEvaluator
{
    public string Area => "cloud";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool) =>
        ProviderEvaluator.Evaluate(Area, component, evidenceByTool);
}

public sealed class IdentityEvaluator : IAreaEvaluator
{
    public string Area => "identity";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool) =>
        ProviderEvaluator.Evaluate(Area, component, evidenceByTool);
}

internal static class ProviderEvaluator
{
    public static AreaOutcome Evaluate(string area, ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("provider", out var native))
        {
            return Evidence.Limitation(area, component, "No provider evidence was supplied; permissions were not granted or no account was approved.");
        }

        if (!Evidence.TryJson(native, out var record))
        {
            return Evidence.Inconclusive(area, component, "Provider evidence is not valid JSON.");
        }

        var granted = record.TryGetProperty("permissions", out var p) && p.ValueKind == JsonValueKind.Array
            ? p.EnumerateArray().Select(e => e.GetString()).Where(s => s is not null).Cast<string>().ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>();
        var required = record.TryGetProperty("requiredPermissions", out var r) && r.ValueKind == JsonValueKind.Array
            ? r.EnumerateArray().Select(e => e.GetString()).Where(s => s is not null).Cast<string>().ToArray()
            : Array.Empty<string>();
        var missing = required.Where(permission => !granted.Contains(permission)).ToArray();
        if (missing.Length > 0)
        {
            return Evidence.Limitation(area, component, $"Provider permissions are limited; missing: {string.Join(", ", missing)}.");
        }

        var findings = record.TryGetProperty("findings", out var f) && f.ValueKind == JsonValueKind.Array
            ? f.EnumerateArray().Select(e => e.GetProperty("id").GetString()).Where(s => s is not null).Cast<string>().ToArray()
            : Array.Empty<string>();
        return findings.Length > 0
            ? new AreaOutcome(area, component.IdentityKey, AreaStatus.Failed, findings, null,
                $"{findings.Length} provider finding(s): {string.Join(", ", findings)}.")
            : new AreaOutcome(area, component.IdentityKey, AreaStatus.Passed, Array.Empty<string>(), null, "Provider evidence reviewed; no findings.");
    }
}

public sealed class SoftwareEvaluator : IAreaEvaluator
{
    public string Area => "software";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        var adapters = new (string Tool, IToolAdapter Adapter)[]
        {
            ("trivy", new TrivyAdapter()), ("osv-scanner", new OsvScannerAdapter()), ("syft", new SyftAdapter()),
        };
        var found = false;
        var failed = 0;
        var requirementIds = new List<string>();
        foreach (var (tool, adapter) in adapters)
        {
            if (!evidenceByTool.TryGetValue(tool, out var native))
            {
                continue;
            }

            found = true;
            var converted = Evidence.Converted(adapter, native, component.IdentityKey);
            if (converted is null)
            {
                return Evidence.Inconclusive(Area, component, $"Software evidence from {tool} could not be converted.");
            }

            failed += converted.Value.Failed;
            requirementIds.AddRange(converted.Value.RequirementIds);
        }

        return !found
            ? Evidence.Limitation(Area, component, "No software evidence was supplied for this component.")
            : failed > 0
                ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, requirementIds, null,
                    $"{failed} vulnerable package(s): {string.Join(", ", requirementIds.Take(3))}.")
                : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, requirementIds, null, "No vulnerabilities in supplied evidence.");
    }
}

public sealed class ContainersEvaluator : IAreaEvaluator
{
    public string Area => "containers";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("syft", out var inventory))
        {
            return Evidence.Limitation(Area, component, "No container inventory was supplied.");
        }

        if (!evidenceByTool.TryGetValue("trivy", out _))
        {
            var names = Evidence.TryJson(inventory, out var root)
                && root.TryGetProperty("artifacts", out var artifacts)
                ? artifacts.EnumerateArray().Select(a => a.GetProperty("name").GetString()).Where(s => s is not null).Cast<string>().ToArray()
                : Array.Empty<string>();
            return Evidence.Limitation(Area, component,
                $"Container inventory lists {string.Join(", ", names)} but no image vulnerability scan was supplied; inventory alone is not coverage.");
        }

        return new ContainersEvaluator().EvaluateWithScan(component, evidenceByTool);
    }

    private AreaOutcome EvaluateWithScan(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        var converted = Evidence.Converted(new TrivyAdapter(), evidenceByTool["trivy"], component.IdentityKey);
        return converted is null
            ? Evidence.Inconclusive(Area, component, "Container scan evidence could not be converted.")
            : converted.Value.Failed > 0
                ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, converted.Value.RequirementIds, null,
                    $"{converted.Value.Failed} vulnerability(ies) in the container image.")
                : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, converted.Value.RequirementIds, null,
                    "Container image scan clean.");
    }
}

public sealed class ResilienceEvaluator : IAreaEvaluator
{
    public string Area => "resilience";

    public AreaOutcome Evaluate(ReconciledComponent component, IReadOnlyDictionary<string, string> evidenceByTool)
    {
        if (!evidenceByTool.TryGetValue("backup", out var native))
        {
            return Evidence.Limitation(Area, component, "No backup or recovery evidence was supplied; recovery coverage is unknown.");
        }

        if (!Evidence.TryJson(native, out var record))
        {
            return Evidence.Inconclusive(Area, component, "Backup evidence is not valid JSON.");
        }

        var encrypted = record.TryGetProperty("encrypted", out var e) && e.GetBoolean();
        var lastBackup = record.TryGetProperty("lastBackup", out var l) ? l.GetString() : null;
        return encrypted && lastBackup is not null
            ? new AreaOutcome(Area, component.IdentityKey, AreaStatus.Passed, Array.Empty<string>(), null,
                $"Encrypted backup recorded at {lastBackup}.")
            : new AreaOutcome(Area, component.IdentityKey, AreaStatus.Failed, Array.Empty<string>(), null,
                "Backup evidence present but incomplete (encryption or timestamp missing).");
    }
}
