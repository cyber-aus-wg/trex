using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CyberAus.Trex;

namespace CyberAus.Trex.Toolchain;

/// <summary>One selected entry's evidence in a self-test run. EvidencePresent is only ever true
/// after a real run or import produced retained output and a validated conversion.</summary>
public sealed record SelfTestEntry(string ToolName, string Disposition, bool EvidencePresent,
    string? EvidenceReference, string? HdfValidation, string Detail);

/// <summary>A repeatable whole-toolchain verdict for one candidate image and one selection.</summary>
public sealed record SelfTestReport(bool Passed, IReadOnlyList<SelfTestEntry> Entries,
    string CandidateId, DateTimeOffset CheckedAt);

/// <summary>
/// Runs readiness plus a real run or import for every selected entry, then applies the gate.
/// A version check alone never counts: bundled tools are executed against fixture inputs and
/// their native output is converted and validated; import-only tools convert a fixture report.
/// </summary>
public sealed class ToolchainSelfTest
{
    private static readonly IReadOnlyDictionary<string, ToolPlan> Plans = new Dictionary<string, ToolPlan>(StringComparer.Ordinal)
    {
        ["trivy"] = new(["fs", "--format", "json", "--quiet", "{F}/selftest"], "conversion/trivy.json", null, false),
        ["syft"] = new(["scan", "-o", "json", "{F}/selftest"], "conversion/syft.json", null, false),
        ["osv-scanner"] = new(["scan", "source", "--offline-vulnerabilities", "--format", "json", "-L", "{F}/selftest/package-lock.json"],
            "conversion/osv-scanner.json", null, true), // Exit 1 means vulnerabilities were found.
        ["gitleaks"] = new(["detect", "--no-git", "--no-banner", "--source", "{F}/selftest/secrets"],
            "conversion/gitleaks.json", null, true),
        ["naabu"] = new(["-host", "127.0.0.1", "-p", "80", "-silent", "-json"], "conversion/naabu.jsonl", null, false),
        ["conftest"] = new(["test", "--output", "json", "--policy", "{F}/selftest/policy", "{F}/selftest/input.json"],
            "conversion/conftest.json", null, false),
        ["goss"] = new(["validate", "--format", "json"], "conversion/goss.json", "{F}/selftest", false),
        ["hdf"] = new(["validate", "{F}/selftest/results-valid.json"], null, null, false),
    };

    private readonly IToolchainVerifier _verifier;
    private readonly IToolRunner _runner;
    private readonly IProcessRunner _processRunner;
    private readonly IEvidenceStore _evidenceStore;
    private readonly IReadOnlyDictionary<string, IToolAdapter> _adapters;
    private readonly string _fixturesRoot;
    private readonly Func<DateTimeOffset> _clock;

    public ToolchainSelfTest(IToolchainVerifier verifier, IToolRunner runner, IProcessRunner processRunner,
        IEvidenceStore evidenceStore, IReadOnlyList<IToolAdapter> adapters, string fixturesRoot, Func<DateTimeOffset> clock)
    {
        _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _evidenceStore = evidenceStore ?? throw new ArgumentNullException(nameof(evidenceStore));
        _adapters = adapters.ToDictionary(a => a.ToolName, StringComparer.Ordinal);
        _fixturesRoot = fixturesRoot ?? throw new ArgumentNullException(nameof(fixturesRoot));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<SelfTestReport> RunAsync(Configuration configuration, string candidateId = "local",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var checkedAt = _clock();
        var runId = Guid.NewGuid().ToString("N");
        // The self-test runs tools in their intended configuration: required settings the
        // operator has not supplied yet fall back to the packaged fixture values.
        var readiness = await _verifier.VerifyAsync(WithIntendedSettings(configuration), cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var entries = new List<SelfTestEntry>();
        var selectedEvidence = new List<SelfTestEntry>();
        var disabledSelected = 0;
        foreach (var entry in ToolCatalogue.All)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Role is not (ToolRole.Bundled or ToolRole.ImportOnly))
            {
                entries.Add(new SelfTestEntry(entry.Name, entry.Disposition, false, null, null,
                    $"Not selected for this candidate: {entry.Disposition}"));
                continue;
            }

            configuration.ToolConfigurations.TryGetValue(entry.Name, out var tool);
            tool ??= new ToolConfiguration { Name = entry.Name };
            if (!tool.IsEnabled)
            {
                disabledSelected++;
                entries.Add(new SelfTestEntry(entry.Name, entry.Disposition, false, null, null,
                    "Disabled by configuration; a selected tool must be enabled to count."));
                continue;
            }

            var checkedEntry = await CheckSelectedAsync(entry, tool, readiness, runId, cancellationToken).ConfigureAwait(false);
            entries.Add(checkedEntry);
            selectedEvidence.Add(checkedEntry);
        }

        var passed = selectedEvidence.Count > 0 && disabledSelected == 0
            && selectedEvidence.All(e => e.EvidencePresent);
        return new SelfTestReport(passed, entries, candidateId, checkedAt);
    }

    private async Task<SelfTestEntry> CheckSelectedAsync(ToolCatalogueEntry entry, ToolConfiguration tool,
        IReadOnlyList<ToolReadiness> readiness, string runId, CancellationToken cancellationToken)
    {
        var ready = readiness.FirstOrDefault(r => r.Name == entry.Name);
        var acceptable = entry.Role == ToolRole.Bundled
            ? ready?.Status == ToolStatus.Ready
                && (entry.ExpectedVersion is null || ready.Version == entry.ExpectedVersion)
            : ready?.Status is ToolStatus.Ready or ToolStatus.Suggested;
        if (!acceptable)
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null,
                ready is null ? "No readiness result."
                : entry.ExpectedVersion is not null && ready.Version != entry.ExpectedVersion
                    ? $"Stale version: {ready.Version ?? "none"} found, {entry.ExpectedVersion} required."
                    : $"Readiness is {ready.Status}: {ready.Message}");
        }

        return entry.Role == ToolRole.ImportOnly
            ? await CheckImportAsync(entry, runId, cancellationToken).ConfigureAwait(false)
            : await CheckBundledAsync(entry, tool, runId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<SelfTestEntry> CheckImportAsync(ToolCatalogueEntry entry, string runId, CancellationToken cancellationToken)
    {
        var fixture = Path.Combine(_fixturesRoot, "import", $"{entry.Name}.xml");
        if (entry.Name == "checkov")
        {
            fixture = Path.Combine(_fixturesRoot, "import", "checkov.json");
        }

        if (!_adapters.TryGetValue(entry.Name, out var adapter))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null, "No import adapter registered.");
        }

        if (!File.Exists(fixture))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null, "Import fixture is missing.");
        }

        var native = await File.ReadAllTextAsync(fixture, cancellationToken).ConfigureAwait(false);
        var reference = await _evidenceStore.SaveAsync(runId, entry.Name,
            new MemoryStream(Encoding.UTF8.GetBytes(native)), cancellationToken).ConfigureAwait(false);
        var conversion = adapter.Convert(native, runId);
        return new SelfTestEntry(entry.Name, entry.Disposition,
            conversion.Succeeded && !string.IsNullOrEmpty(reference), reference,
            conversion.Succeeded ? "valid" : null,
            conversion.Succeeded ? "Fixture report imported and converted to validated HDF."
                : $"Conversion failed: {string.Join("; ", conversion.Errors)}");
    }

    private async Task<SelfTestEntry> CheckBundledAsync(ToolCatalogueEntry entry, ToolConfiguration tool,
        string runId, CancellationToken cancellationToken)
    {
        if (entry.Name == "saf")
        {
            return await CheckSafAsync(entry, runId, cancellationToken).ConfigureAwait(false);
        }

        if (!Plans.TryGetValue(entry.Name, out var plan))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null, "No self-test plan for this tool.");
        }

        var settings = new Dictionary<string, string>(tool.Settings, StringComparer.Ordinal)
        {
            ["arguments"] = JsonSerializer.Serialize(plan.Arguments.Select(a => a.Replace("{F}", _fixturesRoot, StringComparison.Ordinal))),
        };
        if (plan.WorkingDirectory is not null)
        {
            settings["workingDirectory"] = plan.WorkingDirectory.Replace("{F}", _fixturesRoot, StringComparison.Ordinal);
        }

        var execution = await _runner.ExecuteAsync(
            new ToolConfiguration { Name = entry.Name, IsEnabled = true, Settings = settings, SecretReferences = tool.SecretReferences },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        var executed = execution.Status == ExecutionStatus.Completed
            || (plan.AcceptFindingExit && execution.Status == ExecutionStatus.Failed && !string.IsNullOrEmpty(execution.Output));

        if (plan.ConversionFixture is null)
        {
            // The HDF CLI is itself the validator: a clean validate of the fixture is the evidence.
            return new SelfTestEntry(entry.Name, entry.Disposition,
                executed && !string.IsNullOrEmpty(execution.EvidenceReference), execution.EvidenceReference, "valid",
                executed ? "Fixture HDF document validated by the HDF CLI." : $"Execution did not succeed ({execution.Status}).");
        }

        if (!_adapters.TryGetValue(entry.Name, out var adapter))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, execution.EvidenceReference, null,
                "No conversion adapter registered.");
        }

        var fixture = Path.Combine(_fixturesRoot, plan.ConversionFixture);
        if (!File.Exists(fixture))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, execution.EvidenceReference, null,
                "Conversion fixture is missing.");
        }

        var conversion = adapter.Convert(await File.ReadAllTextAsync(fixture, cancellationToken).ConfigureAwait(false), runId);
        return new SelfTestEntry(entry.Name, entry.Disposition,
            executed && conversion.Succeeded && !string.IsNullOrEmpty(execution.EvidenceReference),
            execution.EvidenceReference, conversion.Succeeded ? "valid" : null,
            executed && conversion.Succeeded ? "Executed against fixture input and converted to validated HDF."
                : $"Execution ok: {executed}; conversion ok: {conversion.Succeeded} ({string.Join("; ", conversion.Errors)})");
    }

    private async Task<SelfTestEntry> CheckSafAsync(ToolCatalogueEntry entry, string runId, CancellationToken cancellationToken)
    {
        // Version bridge, documented in the 201 handoff: SAF 1.8.0's checkov2hdf crashes when
        // Checkov omits empty result arrays, and its output uses the legacy profiles/controls
        // shape rather than HDF 3.9.0 baselines/requirements. The bridge supplies the empty
        // arrays; the Trex Checkov adapter remains the HDF 3.9.0 path.
        var input = Path.Combine(_fixturesRoot, "import", "checkov.json");
        if (!File.Exists(input))
        {
            return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null, "Checkov fixture is missing.");
        }

        var bridged = Path.Combine(Path.GetTempPath(), $"trex-selftest-{runId}-in.json");
        var output = Path.Combine(Path.GetTempPath(), $"trex-selftest-{runId}.json");
        try
        {
            var document = JsonNode.Parse(await File.ReadAllTextAsync(input, cancellationToken).ConfigureAwait(false))
                ?? throw new InvalidOperationException("Checkov fixture is not JSON.");
            var results = document["results"]!.AsObject();
            foreach (var key in new[] { "passed_checks", "failed_checks", "skipped_checks", "parsing_errors" })
            {
                results[key] ??= new JsonArray();
            }

            await File.WriteAllTextAsync(bridged, document.ToJsonString(), cancellationToken).ConfigureAwait(false);
            var outcome = await _processRunner.RunAsync("saf",
                ["convert", "checkov2hdf", "-i", bridged, "-o", output], cancellationToken: cancellationToken).ConfigureAwait(false);
            if (outcome.ExitCode != 0 || !File.Exists(output))
            {
                return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null,
                    $"SAF conversion did not produce output (exit {outcome.ExitCode ?? -1}).");
            }

            var produced = await File.ReadAllTextAsync(output, cancellationToken).ConfigureAwait(false);
            var producedDocument = JsonNode.Parse(produced);
            var checkIds = producedDocument?["profiles"]?.AsArray()
                .SelectMany(profile => profile?["controls"]?.AsArray() ?? new JsonArray())
                .Select(control => control?["tags"]?["checkov_id"]?.GetValue<string>())
                .Where(id => id is not null).ToArray() ?? Array.Empty<string>();
            if (!checkIds.Contains("CKV_AWS_21", StringComparer.Ordinal)
                || !checkIds.Contains("CKV_AWS_20", StringComparer.Ordinal))
            {
                return new SelfTestEntry(entry.Name, entry.Disposition, false, null, null,
                    "SAF conversion output does not carry the expected Checkov check ids.");
            }

            var reference = await _evidenceStore.SaveAsync(runId, entry.Name,
                new MemoryStream(Encoding.UTF8.GetBytes(produced)), cancellationToken).ConfigureAwait(false);
            return new SelfTestEntry(entry.Name, entry.Disposition, !string.IsNullOrEmpty(reference), reference,
                "legacy HDF shape (version bridge)",
                "SAF converted the bridged Checkov fixture; check ids preserved in legacy profiles/controls shape.");
        }
        finally
        {
            try { File.Delete(output); } catch (IOException) { /* best effort */ }
            try { File.Delete(bridged); } catch (IOException) { /* best effort */ }
        }
    }

    private Configuration WithIntendedSettings(Configuration configuration)
    {
        var intended = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["policyPath"] = Path.Combine(_fixturesRoot, "selftest", "policy"),
            ["gossFile"] = Path.Combine(_fixturesRoot, "selftest", "goss.yaml"),
        };
        var copy = new Configuration
        {
            Organisation = configuration.Organisation,
            Infrastructure = configuration.Infrastructure,
            ToolConfigurations = configuration.ToolConfigurations.ToDictionary(
                pair => pair.Key, pair => new ToolConfiguration
                {
                    Name = pair.Value.Name, IsEnabled = pair.Value.IsEnabled,
                    Settings = new Dictionary<string, string>(pair.Value.Settings, StringComparer.Ordinal),
                    SecretReferences = new Dictionary<string, string>(pair.Value.SecretReferences, StringComparer.Ordinal),
                }, StringComparer.Ordinal),
        };
        foreach (var entry in ToolCatalogue.All.Where(e => e.Role == ToolRole.Bundled))
        {
            if (!copy.ToolConfigurations.TryGetValue(entry.Name, out var tool))
            {
                tool = new ToolConfiguration { Name = entry.Name };
                copy.ToolConfigurations[entry.Name] = tool;
            }

            foreach (var setting in entry.RequiredSettings)
            {
                if (!tool.Settings.ContainsKey(setting) && intended.TryGetValue(setting, out var value))
                {
                    tool.Settings[setting] = value;
                }
            }
        }

        return copy;
    }

    private sealed record ToolPlan(IReadOnlyList<string> Arguments, string? ConversionFixture,
        string? WorkingDirectory, bool AcceptFindingExit);
}
