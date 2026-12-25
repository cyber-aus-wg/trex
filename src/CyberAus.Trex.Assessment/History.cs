using CyberAus.Trex;

namespace CyberAus.Trex.Assessment;

/// <summary>Historical lookup over the run store. 203 maps this onto <c>IAssessmentHistory</c>
/// for reporting; run records do not change when settings do.</summary>
public sealed class AssessmentHistoryService
{
    private readonly IAssessmentRunStore _store;

    public AssessmentHistoryService(IAssessmentRunStore store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    public Task<IReadOnlyList<AssessmentProgress>> ListAsync(CancellationToken cancellationToken = default) =>
        _store.ListAsync(cancellationToken);

    public Task<AssessmentProgress?> FindAsync(string assessmentId, CancellationToken cancellationToken = default) =>
        _store.FindAsync(assessmentId, cancellationToken);
}
