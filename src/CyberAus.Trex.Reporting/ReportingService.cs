using System.Security.Claims;
using CyberAus.Trex;
using Microsoft.Extensions.DependencyInjection;

namespace CyberAus.Trex.Reporting;

/// <summary>Server-side projections over stored run documents. Every operation checks access
/// and validates the stored documents before projecting anything.</summary>
public sealed class ReportingService
{
    private readonly IRunDocumentStore _store;
    private readonly IAccessPolicy _access;

    public ReportingService(IRunDocumentStore store, IAccessPolicy access)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<OperationResult<RunDocument>> LoadAsync(string runId, ClaimsPrincipal caller,
        CancellationToken cancellationToken = default)
    {
        if (!_access.IsAllowed(caller))
        {
            return OperationResult<RunDocument>.Failure(OperationStatus.Denied, "Access", "The caller does not hold the required claim.");
        }

        var bundle = await _store.FindAsync(runId, cancellationToken).ConfigureAwait(false);
        if (bundle is null)
        {
            return OperationResult<RunDocument>.Failure(OperationStatus.NotFound, "Run", $"No run document exists for {runId}.");
        }

        try
        {
            return OperationResult<RunDocument>.Success(
                RunDocument.Load(bundle.BaselineJson, bundle.SystemJson, bundle.PlanJson, bundle.ResultsJson));
        }
        catch (InvalidDataException ex)
        {
            return OperationResult<RunDocument>.Failure(OperationStatus.Failed, "Run", ex.Message);
        }
    }

    public async Task<OperationResult<ReportSummary>> SummaryAsync(string runId, ClaimsPrincipal caller,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(runId, caller, cancellationToken).ConfigureAwait(false);
        return loaded.Succeeded
            ? OperationResult<ReportSummary>.Success(SummaryProjection.Project(loaded.Value!))
            : OperationResult<ReportSummary>.Failure(loaded.Status, loaded.Errors);
    }

    public async Task<OperationResult<IReadOnlyList<CoverageItem>>> CoverageAsync(string runId, ClaimsPrincipal caller,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(runId, caller, cancellationToken).ConfigureAwait(false);
        return loaded.Succeeded
            ? OperationResult<IReadOnlyList<CoverageItem>>.Success(CoverageProjection.Project(loaded.Value!))
            : OperationResult<IReadOnlyList<CoverageItem>>.Failure(loaded.Status, loaded.Errors);
    }

    public async Task<OperationResult<FindingPage>> FindingsAsync(string runId, string? severity, string? category,
        string? search, int page, int pageSize, ClaimsPrincipal caller, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(runId, caller, cancellationToken).ConfigureAwait(false);
        return loaded.Succeeded
            ? OperationResult<FindingPage>.Success(FindingsProjection.Query(loaded.Value!, severity, category, search, page, pageSize))
            : OperationResult<FindingPage>.Failure(loaded.Status, loaded.Errors);
    }

    public async Task<OperationResult<IReadOnlyList<CorrectiveAction>>> ActionsAsync(string runId, ClaimsPrincipal caller,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(runId, caller, cancellationToken).ConfigureAwait(false);
        return loaded.Succeeded
            ? OperationResult<IReadOnlyList<CorrectiveAction>>.Success(CorrectiveActionsProjection.Project(loaded.Value!))
            : OperationResult<IReadOnlyList<CorrectiveAction>>.Failure(loaded.Status, loaded.Errors);
    }

    public async Task<OperationResult<IReadOnlyList<HistoryEntry>>> HistoryAsync(ClaimsPrincipal caller,
        CancellationToken cancellationToken = default)
    {
        if (!_access.IsAllowed(caller))
        {
            return OperationResult<IReadOnlyList<HistoryEntry>>.Failure(OperationStatus.Denied, "Access", "The caller does not hold the required claim.");
        }

        return OperationResult<IReadOnlyList<HistoryEntry>>.Success(
            await new RunHistory(_store).ListAsync(cancellationToken).ConfigureAwait(false));
    }
}

public static class ReportingRegistration
{
    public static IServiceCollection AddReporting(this IServiceCollection services,
        Func<IServiceProvider, string>? documentStoreRoot = null)
    {
        services.AddSingleton<IRunDocumentStore>(p => new FileRunDocumentStore(
            documentStoreRoot?.Invoke(p) ?? Environment.GetEnvironmentVariable("TREX_DOCUMENTS") ?? "trex-documents"));
        services.AddSingleton<ComparisonService>();
        services.AddSingleton<ReportGenerator>();
        services.AddSingleton<ReportingService>();
        return services;
    }
}
