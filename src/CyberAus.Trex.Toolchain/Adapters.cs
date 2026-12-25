using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using CyberAus.Trex.Hdf;

namespace CyberAus.Trex.Toolchain;

/// <summary>Parse + Report stages: native tool output becomes a schema-validated HDF Results
/// document, or fails without inventing a pass. The native original is retained by the caller.</summary>
public interface IToolAdapter
{
    string ToolName { get; }
    ConversionResult Convert(string nativeOutput, string runId);
}

public sealed record ConversionResult(bool Succeeded, string? HdfJson, IReadOnlyList<string> Errors);

/// <summary>Builds one HDF Results document from finding requirements, then validates it.</summary>
internal sealed class ResultsBuilder
{
    private readonly List<JsonObject> _requirements = new();
    private readonly string _tool;
    private readonly string _runId;
    private readonly DateTimeOffset _now;

    public ResultsBuilder(string tool, string runId, DateTimeOffset now)
    {
        _tool = tool;
        _runId = runId;
        _now = now;
    }

    public void Requirement(string id, string status, double impact, string description, string? codeDesc = null)
    {
        _requirements.Add(new JsonObject
        {
            ["id"] = id,
            ["impact"] = impact,
            ["tags"] = new JsonObject { ["kind"] = status == "FAIL" ? "fail" : "pass" },
            ["title"] = description,
            ["descriptions"] = new JsonArray(new JsonObject { ["label"] = "default", ["data"] = description }),
            ["results"] = new JsonArray(new JsonObject
            {
                ["status"] = status == "FAIL" ? "failed" : "passed",
                ["codeDesc"] = codeDesc ?? id,
                ["startTime"] = _now.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            }),
        });
    }

    public ConversionResult Build()
    {
        if (_requirements.Count == 0)
        {
            Requirement("no-findings", "PASS", 0, $"No findings reported by {_tool}.");
        }

        var document = new JsonObject
        {
            // The schema requires a UUID id; a caller-supplied run id is honoured when it is one.
            ["id"] = Guid.TryParse(_runId, out var runGuid) ? runGuid.ToString() : Guid.NewGuid().ToString(),
            ["timestamp"] = _now.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            ["tool"] = new JsonObject { ["name"] = _tool },
            ["generator"] = new JsonObject { ["name"] = $"trex-{_tool}-to-hdf", ["version"] = "1.0.0" },
            ["baselines"] = new JsonArray(new JsonObject
            {
                ["name"] = _tool,
                ["requirements"] = new JsonArray(_requirements.ToArray()),
            }),
        };
        var json = document.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        var validation = HdfValidator.Validate(HdfDocumentType.Results, json);
        return validation.IsValid
            ? new ConversionResult(true, json, Array.Empty<string>())
            : new ConversionResult(false, null,
                validation.Errors.Select(e => $"Generated HDF is invalid at {e.InstanceLocation}.").ToArray());
    }
}

internal static class NativeJson
{
    /// <summary>Parse native JSON without ever echoing its contents into diagnostics.</summary>
    public static bool TryParse(string nativeOutput, out JsonElement root)
    {
        try
        {
            using var document = JsonDocument.Parse(nativeOutput);
            root = document.RootElement.Clone();
            return true;
        }
        catch (JsonException)
        {
            root = default;
            return false;
        }
    }

    public static ConversionResult Fail(string message) => new(false, null, new[] { message });
}

internal static class AdapterClock
{
    public static DateTimeOffset Now() => DateTimeOffset.UtcNow;
}

public sealed class TrivyAdapter : IToolAdapter
{
    public string ToolName => "trivy";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root))
        {
            return NativeJson.Fail("Native output is not valid JSON.");
        }

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("SchemaVersion", out var schema)
            || !schema.TryGetInt32(out var version) || version != 2)
        {
            return NativeJson.Fail("Unsupported Trivy report version.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        if (!root.TryGetProperty("Results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Trivy report has no Results array.");
        }

        foreach (var result in results.EnumerateArray())
        {
            if (!result.TryGetProperty("Vulnerabilities", out var vulnerabilities)
                || vulnerabilities.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var vulnerability in vulnerabilities.EnumerateArray())
            {
                var id = vulnerability.TryGetProperty("VulnerabilityID", out var idElement) ? idElement.GetString() : null;
                var package = vulnerability.TryGetProperty("PkgName", out var pkg) ? pkg.GetString() : null;
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(package))
                {
                    return NativeJson.Fail("A Trivy vulnerability lacks an id or package name.");
                }

                var installed = vulnerability.TryGetProperty("InstalledVersion", out var iv) ? iv.GetString() : "?";
                var fixedTo = vulnerability.TryGetProperty("FixedVersion", out var fv) ? fv.GetString() : "no fix";
                var severity = vulnerability.TryGetProperty("Severity", out var sev) ? sev.GetString() : "UNKNOWN";
                builder.Requirement($"{id} {package}@{installed}", "FAIL",
                    severity.ToUpperInvariant() switch { "CRITICAL" => 1.0, "HIGH" => 0.8, "MEDIUM" => 0.5, "LOW" => 0.2, _ => 0.3 },
                    $"{package} {installed} is vulnerable to {id} ({severity}); fixed in {fixedTo}.",
                    $"{package} {installed}");
            }
        }

        return builder.Build();
    }
}

public sealed class SyftAdapter : IToolAdapter
{
    public string ToolName => "syft";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root)
            || !root.TryGetProperty("artifacts", out var artifacts) || artifacts.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Native output is not a Syft JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var artifact in artifacts.EnumerateArray())
        {
            var name = artifact.TryGetProperty("name", out var n) ? n.GetString() : null;
            var version = artifact.TryGetProperty("version", out var v) ? v.GetString() : null;
            if (string.IsNullOrEmpty(name))
            {
                return NativeJson.Fail("A Syft artifact lacks a name.");
            }

            builder.Requirement($"{name}@{version ?? "unknown"}", "PASS", 0, $"Inventoried package {name} {version ?? "unknown"}.");
        }

        return builder.Build();
    }
}

public sealed class GitleaksAdapter : IToolAdapter
{
    public string ToolName => "gitleaks";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root) || root.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Native output is not a Gitleaks JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var finding in root.EnumerateArray())
        {
            var rule = finding.TryGetProperty("RuleID", out var r) ? r.GetString() : null;
            var file = finding.TryGetProperty("File", out var f) ? f.GetString() : null;
            var line = finding.TryGetProperty("StartLine", out var l) && l.TryGetInt32(out var n) ? n : 0;
            if (string.IsNullOrEmpty(rule) || string.IsNullOrEmpty(file))
            {
                return NativeJson.Fail("A Gitleaks finding lacks a rule or file.");
            }

            // Deliberately never copy Match or Secret into HDF: the finding is evidence of
            // exposure, not the credential itself.
            builder.Requirement($"{rule} {file}:{line}", "FAIL", 0.8,
                $"Possible secret matching rule '{rule}' in {file} at line {line}.");
        }

        return builder.Build();
    }
}

public sealed class NaabuAdapter : IToolAdapter
{
    public string ToolName => "naabu";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        var seen = 0;
        foreach (var line in nativeOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.Trim() == "[]")
            {
                continue; // An empty JSON array reports no open ports.
            }

            if (!NativeJson.TryParse(line, out var entry)
                || !entry.TryGetProperty("ip", out var ip) || !entry.TryGetProperty("port", out var port)
                || !port.TryGetInt32(out var portNumber))
            {
                return NativeJson.Fail("A Naabu output line is not a valid port record.");
            }

            seen++;
            builder.Requirement($"{ip.GetString()}:{portNumber}/tcp", "FAIL", 0.5,
                $"Port {portNumber}/tcp is open on {ip.GetString()}.");
        }

        return builder.Build();
    }
}

public sealed class ConftestAdapter : IToolAdapter
{
    public string ToolName => "conftest";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root)
            || !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Native output is not a Conftest JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var result in results.EnumerateArray())
        {
            if (result.TryGetProperty("failures", out var failures) && failures.ValueKind == JsonValueKind.Array)
            {
                foreach (var failure in failures.EnumerateArray())
                {
                    var message = failure.TryGetProperty("msg", out var m) ? m.GetString() : "policy failure";
                    builder.Requirement($"conftest failure: {message}", "FAIL", 0.6, message);
                }
            }

            if (result.TryGetProperty("successes", out var successes) && successes.ValueKind == JsonValueKind.Array)
            {
                foreach (var success in successes.EnumerateArray())
                {
                    var message = success.TryGetProperty("msg", out var m) ? m.GetString() : "policy passed";
                    builder.Requirement($"conftest: {message}", "PASS", 0, message);
                }
            }
        }

        return builder.Build();
    }
}

public sealed class GossAdapter : IToolAdapter
{
    public string ToolName => "goss";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root)
            || !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Native output is not a Goss JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var result in results.EnumerateArray())
        {
            var id = result.TryGetProperty("resourceId", out var r) ? r.GetString() : null;
            if (string.IsNullOrEmpty(id)
                || !result.TryGetProperty("result", out var passed) || passed.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                return NativeJson.Fail("A Goss result lacks a resource id or outcome.");
            }

            builder.Requirement(id, passed.GetBoolean() ? "PASS" : "FAIL", passed.GetBoolean() ? 0 : 0.5,
                $"Goss check '{id}' {(passed.GetBoolean() ? "passed" : "failed")}.");
        }

        return builder.Build();
    }
}

public sealed class NmapXmlAdapter : IToolAdapter
{
    public string ToolName => "nmap";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        var document = new XmlDocument();
        try
        {
            document.LoadXml(nativeOutput);
        }
        catch (XmlException)
        {
            return NativeJson.Fail("Native output is not valid Nmap XML.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        var hosts = document.SelectNodes("//host");
        if (hosts is null)
        {
            return builder.Build();
        }

        foreach (XmlNode host in hosts)
        {
            var address = host.SelectSingleNode("address/@addr")?.Value;
            if (string.IsNullOrEmpty(address))
            {
                continue;
            }

            var ports = host.SelectNodes("ports/port");
            if (ports is null)
            {
                continue;
            }

            foreach (XmlNode port in ports)
            {
                if (port.SelectSingleNode("state/@state")?.Value != "open")
                {
                    continue;
                }

                var portId = port.SelectSingleNode("@portid")?.Value;
                var protocol = port.SelectSingleNode("@protocol")?.Value ?? "tcp";
                var service = port.SelectSingleNode("service/@name")?.Value;
                builder.Requirement($"{address}:{portId}/{protocol}", "FAIL", 0.4,
                    $"Port {portId}/{protocol} is open on {address}{(service is null ? "." : $" (service {service}).")}");
            }
        }

        return builder.Build();
    }
}

public sealed class OsvScannerAdapter : IToolAdapter
{
    public string ToolName => "osv-scanner";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root)
            || !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return NativeJson.Fail("Native output is not an OSV-Scanner JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var result in results.EnumerateArray())
        {
            if (!result.TryGetProperty("packages", out var packages) || packages.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var package in packages.EnumerateArray())
            {
                var name = package.GetProperty("package").TryGetProperty("name", out var n) ? n.GetString() : null;
                var version = package.GetProperty("package").TryGetProperty("version", out var v) ? v.GetString() : null;
                if (string.IsNullOrEmpty(name))
                {
                    return NativeJson.Fail("An OSV-Scanner package lacks a name.");
                }

                if (!package.TryGetProperty("groups", out var groups) || groups.ValueKind != JsonValueKind.Array)
                {
                    builder.Requirement($"{name}@{version ?? "unknown"}", "PASS", 0, $"Inventoried package {name} {version ?? "unknown"} with no known vulnerabilities.");
                    continue;
                }

                foreach (var group in groups.EnumerateArray())
                {
                    var ids = group.TryGetProperty("ids", out var idArray) && idArray.ValueKind == JsonValueKind.Array
                        ? idArray.EnumerateArray().Select(e => e.GetString()).Where(s => s is not null).ToArray()
                        : Array.Empty<string>();
                    if (ids.Length == 0)
                    {
                        continue;
                    }

                    builder.Requirement($"{ids[0]} {name}@{version ?? "unknown"}", "FAIL", 0.6,
                        $"Package {name} {version ?? "unknown"} has known vulnerability {ids[0]}.");
                }
            }
        }

        return builder.Build();
    }
}

public sealed class CheckovAdapter : IToolAdapter
{
    public string ToolName => "checkov";

    public ConversionResult Convert(string nativeOutput, string runId)
    {
        if (!NativeJson.TryParse(nativeOutput, out var root)
            || !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Object)
        {
            return NativeJson.Fail("Native output is not a Checkov JSON report.");
        }

        var builder = new ResultsBuilder(ToolName, runId, AdapterClock.Now());
        foreach (var (arrayName, status) in new[] { ("failed_checks", "FAIL"), ("passed_checks", "PASS") })
        {
            if (!results.TryGetProperty(arrayName, out var checks) || checks.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var check in checks.EnumerateArray())
            {
                var id = check.TryGetProperty("check_id", out var c) ? c.GetString() : null;
                var resource = check.TryGetProperty("resource", out var r) ? r.GetString() : null;
                if (string.IsNullOrEmpty(id))
                {
                    return NativeJson.Fail("A Checkov check lacks an id.");
                }

                builder.Requirement($"{id} {resource ?? "unknown resource"}", status, status == "FAIL" ? 0.6 : 0,
                    $"Checkov {id} on {resource ?? "unknown resource"} {status.ToLowerInvariant()}.");
            }
        }

        return builder.Build();
    }
}
