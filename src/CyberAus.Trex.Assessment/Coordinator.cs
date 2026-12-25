using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberAus.Trex;
using Microsoft.Extensions.Logging;

namespace CyberAus.Trex.Assessment;

public interface IAssessmentRunStore
{
    Task SaveAsync(AssessmentProgress progress, CancellationToken cancellationToken = default);
    Task<AssessmentProgress?> FindAsync(string assessmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssessmentProgress>> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>Persists each run as one JSON document, replaced atomically.</summary>
public sealed class FileAssessmentRunStore : IAssessmentRunStore
{
    private readonly string _root;

    public FileAssessmentRunStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _root = Path.GetFullPath(rootDirectory);
    }

    private string PathFor(string assessmentId)
    {
        if (!Guid.TryParse(assessmentId, out _))
        {
            throw new ArgumentException("The assessment id is not a run identifier.", nameof(assessmentId));
        }

        return Path.Combine(_root, $"{assessmentId}.json");
    }

    public async Task SaveAsync(AssessmentProgress progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_root);
        var temporary = Path.Combine(_root, $"{progress.AssessmentId}.{Guid.NewGuid():N}.tmp");
        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer.SerializeAsync(stream, progress, ConfigurationJson.Options, cancellationToken)
                .ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporary, PathFor(progress.AssessmentId), overwrite: true);
    }

    public async Task<AssessmentProgress?> FindAsync(string assessmentId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = PathFor(assessmentId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<AssessmentProgress>(stream, ConfigurationJson.Options, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AssessmentProgress>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(_root))
        {
            return Array.Empty<AssessmentProgress>();
        }

        var runs = new List<AssessmentProgress>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            await using var stream = File.OpenRead(path);
            var run = await JsonSerializer.DeserializeAsync<AssessmentProgress>(stream, ConfigurationJson.Options, cancellationToken)
                .ConfigureAwait(false);
            if (run is not null)
            {
                runs.Add(run);
            }
        }

        return runs.OrderByDescending(r => r.StartedAt).ToArray();
    }
}

/// <summary>
/// Host-owned assessment execution. RunAsync starts the run and returns immediately; the
/// caller may disconnect and later observe the same run by id. Duplicate submissions for the
/// same saved configuration return the in-flight run instead of starting a second one.
/// </summary>
public sealed class AssessmentCoordinator : IAssessmentCoordinator
{
    private readonly IReadOnlyList<IInventorySource> _sources;
    private readonly IReadOnlyList<IAreaEvaluator> _evaluators;
    private readonly IAssessmentRunStore _store;
    private readonly Func<DateTimeOffset> _clock;
    private readonly ILogger<AssessmentCoordinator> _logger;
    private readonly Func<ReconciledComponent, IReadOnlyDictionary<string, string>> _evidenceProvider;
    private readonly ConcurrentDictionary<string, RunState> _active = new(StringComparer.Ordinal);

    public AssessmentCoordinator(IReadOnlyList<IInventorySource> sources, IReadOnlyList<IAreaEvaluator> evaluators,
        IAssessmentRunStore store, Func<DateTimeOffset> clock, ILogger<AssessmentCoordinator> logger,
        Func<ReconciledComponent, IReadOnlyDictionary<string, string>>? evidenceProvider = null)
    {
        _sources = sources ?? throw new ArgumentNullException(nameof(sources));
        _evaluators = evaluators ?? throw new ArgumentNullException(nameof(evaluators));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _evidenceProvider = evidenceProvider ?? (_ => new Dictionary<string, string>());
    }

    public async Task<AssessmentProgress> RunAsync(Configuration configuration, IProgress<AssessmentProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var initial = new AssessmentProgress
        {
            AssessmentId = Guid.NewGuid().ToString(),
            OrganisationName = configuration.Organisation?.Name ?? string.Empty,
            Status = AssessmentStatus.InProgress,
            StartedAt = _clock(),
        };
        var errors = configuration.Validate();
        if (errors.Count > 0)
        {
            initial.Status = AssessmentStatus.Failed;
            initial.Errors.AddRange(errors.Select(e => $"{e.Path}: {e.Message}"));
            await _store.SaveAsync(initial, cancellationToken).ConfigureAwait(false);
            return initial;
        }

        var fingerprint = Fingerprint(configuration);
        if (_active.TryGetValue(fingerprint, out var existing))
        {
            var current = await _store.FindAsync(existing.AssessmentId, cancellationToken).ConfigureAwait(false);
            if (current is { Status: AssessmentStatus.InProgress })
            {
                _logger.LogInformation("Duplicate submission returned in-flight run {RunId}.", existing.AssessmentId);
                return current;
            }

            _active.TryRemove(fingerprint, out _);
        }

        await _store.SaveAsync(initial, cancellationToken).ConfigureAwait(false);
        progress?.Report(initial);
        var state = new RunState(initial.AssessmentId, new CancellationTokenSource());
        _active[fingerprint] = state;
        _ = Task.Run(() => ExecuteAsync(configuration, initial, state), CancellationToken.None);
        return new AssessmentProgress
        {
            AssessmentId = initial.AssessmentId,
            OrganisationName = initial.OrganisationName,
            Status = initial.Status,
            StartedAt = initial.StartedAt,
            Progress = initial.Progress,
        };
    }

    public async Task<AssessmentProgress?> GetAsync(string assessmentId) =>
        await _store.FindAsync(assessmentId).ConfigureAwait(false);

    public Task CancelAsync(string assessmentId)
    {
        foreach (var state in _active.Values.Where(s => s.AssessmentId == assessmentId))
        {
            state.Cancellation.Cancel();
        }

        return Task.CompletedTask;
    }

    private async Task ExecuteAsync(Configuration configuration, AssessmentProgress progress, RunState state)
    {
        using var registration = state.Cancellation.Token.Register(() => _logger.LogInformation(
            "Run {RunId} cancellation requested.", progress.AssessmentId));
        try
        {
            var inventory = InventoryReconciler.Reconcile(_sources, configuration, new HashSet<string>());
            var total = inventory.Components.Count * _evaluators.Count;
            foreach (var component in inventory.Components)
            {
                foreach (var evaluator in _evaluators)
                {
                    if (state.Cancellation.IsCancellationRequested)
                    {
                        await FinishAsync(progress, AssessmentStatus.Cancelled, "Cancelled by the operator.");
                        return;
                    }

                    var outcome = Evaluate(evaluator, component);
                    var group = new AssessmentGroup
                    {
                        Name = evaluator.Area,
                        Status = outcome.Status == AreaStatus.Passed
                            ? ExecutionStatus.Completed : ExecutionStatus.Failed,
                        Message = outcome.Detail,
                    };
                    group.Tools.Add(new ToolExecution
                    {
                        ToolName = evaluator.Area,
                        Status = group.Status,
                        Output = outcome.Detail,
                        Errors = group.Status == ExecutionStatus.Failed ? new List<string> { outcome.Detail } : new List<string>(),
                    });
                    progress.Groups.Add(group);
                    progress.Progress = total == 0 ? null : 100.0 * progress.Groups.Count / total;
                    progress.HasResults = progress.Groups.Any(g => g.Status == ExecutionStatus.Completed);
                    await _store.SaveAsync(progress).ConfigureAwait(false);
                }
            }

            await FinishAsync(progress, progress.Groups.All(g => g.Status == ExecutionStatus.Completed)
                ? AssessmentStatus.Completed : AssessmentStatus.Failed, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Run {RunId} failed.", progress.AssessmentId);
            await FinishAsync(progress, AssessmentStatus.Failed, "The assessment could not be completed.");
        }
        finally
        {
            _active.TryRemove(Fingerprint(configuration), out _);
            state.Cancellation.Dispose();
        }
    }

    private async Task FinishAsync(AssessmentProgress progress, AssessmentStatus status, string? message)
    {
        progress.Status = status;
        progress.Elapsed = progress.StartedAt is { } started ? _clock() - started : null;
        if (message is not null)
        {
            progress.Errors.Add(message);
        }

        await _store.SaveAsync(progress).ConfigureAwait(false);
    }

    private AreaOutcome Evaluate(IAreaEvaluator evaluator, ReconciledComponent component)
    {
        try
        {
            return evaluator.Evaluate(component, _evidenceProvider(component));
        }
        catch (Exception ex)
        {
            return new AreaOutcome(evaluator.Area, component.IdentityKey, AreaStatus.Inconclusive,
                Array.Empty<string>(), null, $"Evaluator failed: {ex.GetType().Name}.");
        }
    }

    private static string Fingerprint(Configuration configuration)
    {
        var json = JsonSerializer.Serialize(configuration, ConfigurationJson.Options);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private sealed record RunState(string AssessmentId, CancellationTokenSource Cancellation);
}
