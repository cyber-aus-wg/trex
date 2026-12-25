using System.Diagnostics;
using System.Text;
using System.Text.Json;
using CyberAus.Trex;
using Microsoft.Extensions.Logging;

namespace CyberAus.Trex.Toolchain;

/// <summary>A child process result. ExitCode is null when the process never started or was cancelled.</summary>
public sealed record ProcessOutcome(int? ExitCode, string StandardOutput, string StandardError, bool Cancelled);

/// <summary>Runs one executable without a shell. Cancellation kills the whole process tree.</summary>
public interface IProcessRunner
{
    Task<ProcessOutcome> RunAsync(string fileName, IReadOnlyList<string> arguments,
        string? workingDirectory = null, CancellationToken cancellationToken = default);
}

/// <summary>Runs executables as child processes, capturing both streams. No shell is involved.</summary>
public sealed class SystemProcessRunner : IProcessRunner
{
    public async Task<ProcessOutcome> RunAsync(string fileName, IReadOnlyList<string> arguments,
        string? workingDirectory = null, CancellationToken cancellationToken = default)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
            },
        };
        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        try
        {
            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return new ProcessOutcome(process.ExitCode,
                await outputTask.ConfigureAwait(false), await errorTask.ConfigureAwait(false), false);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            return new ProcessOutcome(null, string.Empty, string.Empty, true);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return new ProcessOutcome(null, string.Empty, string.Empty, false);
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            // The process already exited between the check and the kill.
        }
    }
}

/// <summary>Retains native output under a run directory, keyed by a traversal-safe reference.</summary>
public sealed class FileEvidenceStore : IEvidenceStore
{
    private readonly string _root;

    public FileEvidenceStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _root = Path.GetFullPath(rootDirectory);
    }

    public async Task<string> SaveAsync(string assessmentId, string toolName, Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        cancellationToken.ThrowIfCancellationRequested();
        var folder = Path.Combine(_root, Safe(assessmentId));
        Directory.CreateDirectory(folder);
        var reference = $"{Safe(assessmentId)}/{Safe(toolName)}-{Guid.NewGuid():N}.bin";
        await using var file = new FileStream(Path.Combine(folder, Path.GetFileName(reference)),
            new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write });
        await content.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
        await file.FlushAsync(cancellationToken).ConfigureAwait(false);
        return reference;
    }

    public Task<Stream> OpenAsync(string evidenceReference, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(evidenceReference);
        cancellationToken.ThrowIfCancellationRequested();
        var path = Path.GetFullPath(Path.Combine(_root, evidenceReference));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The evidence reference escapes the evidence store.", nameof(evidenceReference));
        }

        return Task.FromResult<Stream>(File.OpenRead(path));
    }

    private static string Safe(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            builder.Append(char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-');
        }

        return builder.Length == 0 ? "unnamed" : builder.ToString();
    }
}

/// <summary>Validate → Prepare → Execute → Collect for one configured tool (Parse/Report are the adapters).</summary>
public sealed class ToolRunner : IToolRunner
{
    private readonly IProcessRunner _runner;
    private readonly IEvidenceStore _store;
    private readonly Func<DateTimeOffset> _clock;
    private readonly ILogger<ToolRunner> _logger;
    private readonly IReadOnlyDictionary<string, ToolCatalogueEntry> _catalogue;

    public ToolRunner(IProcessRunner runner, IEvidenceStore store, Func<DateTimeOffset> clock, ILogger<ToolRunner> logger,
        IReadOnlyList<ToolCatalogueEntry>? catalogue = null)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _catalogue = (catalogue ?? ToolCatalogue.All).ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<ToolExecution> ExecuteAsync(
        ToolConfiguration tool, IProgress<ToolExecution>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tool);
        var execution = new ToolExecution { ToolName = tool.Name, Status = ExecutionStatus.NotStarted };
        progress?.Report(execution);

        // Validate: configuration errors must not reach tool dispatch.
        var errors = tool.Validate();
        if (errors.Count > 0)
        {
            execution.Status = ExecutionStatus.Failed;
            execution.EndedAt = _clock();
            execution.Errors.AddRange(errors.Select(e => $"Invalid configuration at {e.Path}."));
            return execution;
        }

        // Prepare: resolve the executable from the catalogue and arguments from settings.
        if (!_catalogue.TryGetValue(tool.Name, out var entry) || entry.Executable is null)
        {
            execution.Status = ExecutionStatus.Failed;
            execution.EndedAt = _clock();
            execution.Errors.Add($"Tool '{tool.Name}' is not a bundled executable.");
            return execution;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            execution.Status = ExecutionStatus.Cancelled;
            execution.EndedAt = _clock();
            execution.Errors.Add("Cancelled before execution started.");
            return execution;
        }

        // Execute.
        execution.Status = ExecutionStatus.InProgress;
        execution.StartedAt = _clock();
        progress?.Report(execution);
        ProcessOutcome outcome;
        try
        {
            outcome = await _runner.RunAsync(entry.Executable, Arguments(tool),
                tool.Settings.TryGetValue("workingDirectory", out var directory) ? directory : null,
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            execution.Status = ExecutionStatus.Cancelled;
            execution.EndedAt = _clock();
            execution.Errors.Add("Cancelled by the operator.");
            progress?.Report(execution);
            return execution;
        }

        execution.EndedAt = _clock();
        // Some tools report only on stderr (gitleaks); retain whichever stream carried the output.
        execution.Output = string.IsNullOrEmpty(outcome.StandardOutput) ? outcome.StandardError : outcome.StandardOutput;
        if (outcome.Cancelled)
        {
            execution.Status = ExecutionStatus.Cancelled;
            execution.Errors.Add("Cancelled by the operator.");
        }
        else if (outcome.ExitCode != 0)
        {
            execution.Status = ExecutionStatus.Failed;
            // Sanitised: report the exit code only, never raw stderr (it can quote secrets or paths).
            execution.Errors.Add($"Tool exited with code {outcome.ExitCode ?? -1}.");
        }
        else
        {
            execution.Status = ExecutionStatus.Completed;
        }

        // Collect: retain native output whatever the outcome, so failures stay reviewable.
        try
        {
            execution.EvidenceReference = await _store.SaveAsync(
                $"run-{Guid.NewGuid():N}", tool.Name,
                new MemoryStream(Encoding.UTF8.GetBytes(outcome.StandardOutput)), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            execution.Errors.Add("Native output could not be retained.");
        }

        _logger.LogInformation("Tool {Tool} {Status} in {DurationMs} ms",
            tool.Name, execution.Status, execution.Elapsed?.TotalMilliseconds ?? 0);
        progress?.Report(execution);
        return execution;
    }

    /// <summary>Arguments come from the <c>arguments</c> setting as a JSON array; absent means none.</summary>
    private static IReadOnlyList<string> Arguments(ToolConfiguration tool)
    {
        if (!tool.Settings.TryGetValue("arguments", out var raw))
        {
            return Array.Empty<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(raw) ?? Array.Empty<string>();
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }
}
