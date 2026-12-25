using System.Diagnostics;
using System.Text.RegularExpressions;
using CyberAus.Trex;

namespace CyberAus.Trex.Toolchain;

public enum ToolRole { Bundled, ImportOnly, External, Deferred }

/// <summary>One catalogue entry. Disposition is the recorded decision for this release; readiness is runtime state.</summary>
public sealed record ToolCatalogueEntry(
    string Name, string Area, ToolRole Role,
    string? Executable, IReadOnlyList<string>? VersionArguments, string? ExpectedVersion,
    IReadOnlyList<string> RequiredSettings, IReadOnlyList<string> RequiredSecretReferences,
    IReadOnlyList<string> Dependencies, string DocumentationUrl, string Licence, string Disposition);

public sealed record VersionProbeResult(bool Succeeded, string Output);

/// <summary>Locates executables and asks them for their version. No shell is involved.</summary>
public interface IExecutableProbe
{
    bool Exists(string executable);

    Task<VersionProbeResult> ProbeVersionAsync(
        string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken = default);
}

/// <summary>Checks every catalogue entry against the saved configuration and the live host.</summary>
public sealed class ToolchainVerifier : IToolchainVerifier
{
    private static readonly Regex VersionPattern = new(
        @"\b(\d+\.\d+\.\d+)\b", RegexOptions.CultureInvariant);

    private readonly IExecutableProbe _probe;
    private readonly Func<DateTimeOffset> _clock;
    private readonly IReadOnlyList<ToolCatalogueEntry> _catalogue;

    public ToolchainVerifier(IExecutableProbe probe, Func<DateTimeOffset> clock,
        IReadOnlyList<ToolCatalogueEntry>? catalogue = null)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _catalogue = catalogue ?? ToolCatalogue.All;
    }

    public async Task<IReadOnlyList<ToolReadiness>> VerifyAsync(
        Configuration configuration, IProgress<ToolReadiness>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var results = new List<ToolReadiness>();
        foreach (var entry in _catalogue)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var readiness = await CheckAsync(entry, configuration, cancellationToken).ConfigureAwait(false);
            results.Add(readiness);
            progress?.Report(readiness);
        }

        return results;
    }

    private async Task<ToolReadiness> CheckAsync(
        ToolCatalogueEntry entry, Configuration configuration, CancellationToken cancellationToken)
    {
        var base_ = new ToolReadiness
        {
            Name = entry.Name,
            DocumentationUrl = entry.DocumentationUrl,
            CheckedAt = _clock(),
        };
        configuration.ToolConfigurations.TryGetValue(entry.Name, out var tool);
        tool ??= new ToolConfiguration { Name = entry.Name };

        if (!tool.IsEnabled)
        {
            return Done(base_, ToolStatus.Disabled, "Disabled by configuration.");
        }

        var errors = tool.Validate();
        if (errors.Count > 0)
        {
            return Done(base_, ToolStatus.Misconfigured,
                $"Invalid configuration: {string.Join("; ", errors.Select(e => e.Path))}.");
        }

        var missingSetting = entry.RequiredSettings.FirstOrDefault(s => !tool.Settings.ContainsKey(s));
        if (missingSetting is not null)
        {
            return Done(base_, ToolStatus.Misconfigured, $"Setting '{missingSetting}' is required.");
        }

        var missingSecret = entry.RequiredSecretReferences.FirstOrDefault(s => !tool.SecretReferences.ContainsKey(s));
        if (missingSecret is not null)
        {
            return Done(base_, ToolStatus.Misconfigured, $"Secret reference '{missingSecret}' is required.");
        }

        if (entry.Role != ToolRole.Bundled)
        {
            return Done(base_, entry.Role == ToolRole.Deferred ? ToolStatus.Optional : ToolStatus.Suggested,
                entry.Disposition);
        }

        if (entry.Executable is null || !_probe.Exists(entry.Executable))
        {
            return Done(base_, ToolStatus.MissingDependency, $"Executable '{entry.Executable}' was not found.");
        }

        var missingDependency = entry.Dependencies.FirstOrDefault(d => !_probe.Exists(d));
        if (missingDependency is not null)
        {
            return Done(base_, ToolStatus.MissingDependency, $"Dependency '{missingDependency}' was not found.");
        }

        var probe = await _probe.ProbeVersionAsync(
            entry.Executable, entry.VersionArguments ?? Array.Empty<string>(), cancellationToken).ConfigureAwait(false);
        if (!probe.Succeeded)
        {
            return Done(base_, ToolStatus.Unknown, "The version check failed.");
        }

        var found = VersionPattern.Match(probe.Output).Groups[1].Value;
        if (found.Length == 0)
        {
            return Done(base_, ToolStatus.Unknown, "The version check did not report a version.");
        }

        base_.Version = found;
        return entry.ExpectedVersion is not null && found != entry.ExpectedVersion
            ? Done(base_, ToolStatus.Misconfigured, $"Version {found} found; {entry.ExpectedVersion} is required.")
            : Done(base_, ToolStatus.Ready, $"Version {found}.");
    }

    private static ToolReadiness Done(ToolReadiness readiness, ToolStatus status, string message)
    {
        readiness.Status = status;
        readiness.Message = message;
        return readiness;
    }
}

/// <summary>Searches PATH for executables and runs version probes as child processes.</summary>
public sealed class SystemExecutableProbe : IExecutableProbe
{
    public bool Exists(string executable)
    {
        if (string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        if (executable.Contains('/') || executable.Contains('\\'))
        {
            return File.Exists(executable);
        }

        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                continue;
            }

            foreach (var candidate in new[] { Path.Combine(directory, executable), Path.Combine(directory, executable + ".exe") })
            {
                if (File.Exists(candidate))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public async Task<VersionProbeResult> ProbeVersionAsync(
        string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken = default)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                },
            };
            foreach (var argument in arguments)
            {
                process.StartInfo.ArgumentList.Add(argument);
            }

            process.Start();
            // Some tools report their version on stderr (naabu), so check both streams.
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            var output = await outputTask.ConfigureAwait(false);
            var errors = await errorTask.ConfigureAwait(false);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return new VersionProbeResult(process.ExitCode == 0, string.Concat(output, "\n", errors));
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException)
        {
            if (ex is OperationCanceledException)
            {
                throw;
            }

            return new VersionProbeResult(false, string.Empty);
        }
    }
}
