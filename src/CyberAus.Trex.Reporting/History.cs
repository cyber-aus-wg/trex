using System.Text.Json;
using CyberAus.Trex;

namespace CyberAus.Trex.Reporting;

public sealed record RunDocumentBundle(string RunId, string BaselineJson, string SystemJson, string PlanJson, string ResultsJson);

public interface IRunDocumentStore
{
    Task SaveAsync(RunDocumentBundle bundle, CancellationToken cancellationToken = default);
    Task<RunDocumentBundle?> FindAsync(string runId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RunDocumentBundle>> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>Persists each run's four documents as one JSON bundle, replaced atomically, so a
/// later run can never mutate an earlier run's evidence.</summary>
public sealed class FileRunDocumentStore : IRunDocumentStore
{
    private readonly string _root;

    public FileRunDocumentStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _root = Path.GetFullPath(rootDirectory);
    }

    private string PathFor(string runId)
    {
        if (!Guid.TryParse(runId, out _))
        {
            throw new ArgumentException("The run id is not a run identifier.", nameof(runId));
        }

        return Path.Combine(_root, $"{runId}.json");
    }

    public async Task SaveAsync(RunDocumentBundle bundle, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_root);
        var temporary = Path.Combine(_root, $"{bundle.RunId}.{Guid.NewGuid():N}.tmp");
        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer.SerializeAsync(stream, bundle, ConfigurationJson.Options, cancellationToken)
                .ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporary, PathFor(bundle.RunId), overwrite: true);
    }

    public async Task<RunDocumentBundle?> FindAsync(string runId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = PathFor(runId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<RunDocumentBundle>(stream, ConfigurationJson.Options, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<RunDocumentBundle>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(_root))
        {
            return Array.Empty<RunDocumentBundle>();
        }

        var bundles = new List<RunDocumentBundle>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            await using var stream = File.OpenRead(path);
            var bundle = await JsonSerializer.DeserializeAsync<RunDocumentBundle>(stream, ConfigurationJson.Options, cancellationToken)
                .ConfigureAwait(false);
            if (bundle is not null)
            {
                bundles.Add(bundle);
            }
        }

        return bundles;
    }
}

public sealed record HistoryEntry(string RunId, DateTimeOffset Timestamp, int FailedResults, int PassedResults);

/// <summary>Historical summaries computed from each stored run's own documents.</summary>
public sealed class RunHistory
{
    private readonly IRunDocumentStore _store;

    public RunHistory(IRunDocumentStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

    public async Task<IReadOnlyList<HistoryEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        var entries = new List<HistoryEntry>();
        foreach (var bundle in await _store.ListAsync(cancellationToken).ConfigureAwait(false))
        {
            var document = RunDocument.Load(bundle.BaselineJson, bundle.SystemJson, bundle.PlanJson, bundle.ResultsJson);
            var summary = SummaryProjection.Project(document);
            var timestamp = document.Results.TryGetProperty("timestamp", out var t)
                && DateTimeOffset.TryParse(t.GetString(), out var parsed) ? parsed : DateTimeOffset.MinValue;
            entries.Add(new HistoryEntry(bundle.RunId, timestamp, summary.FailedResults, summary.PassedResults));
        }

        return entries.OrderByDescending(e => e.Timestamp).ToArray();
    }
}
