using CyberAus.Trex;

namespace CyberAus.Trex.Web.ViewModels;

/// <summary>Wizard draft state, retained across steps and edits. Only the review step may
/// start a run, and only once.</summary>
public sealed class WizardState
{
    public OrganisationViewModel Organisation { get; } = new();
    public InfrastructureViewModel Infrastructure { get; } = new();
    public string Scope { get; set; } = string.Empty;
    public IReadOnlyList<string> Exclusions { get; set; } = Array.Empty<string>();
    public bool AuthorisationAcknowledged { get; set; }
    public int CurrentStep { get; set; }
    public bool Starting { get; private set; }

    public bool CanStart => AuthorisationAcknowledged && !Starting
        && Organisation.IsValid && Scope.Length > 0;

    public bool TryBeginStart()
    {
        if (!CanStart)
        {
            return false;
        }

        Starting = true;
        return true;
    }

    public void FinishStart() => Starting = false;
}

public sealed class ReviewViewModel
{
    public required WizardState State { get; init; }
    public bool CanStart => State.CanStart;
    public IReadOnlyList<string> Warnings => State.Infrastructure.Services
        .Where(s => s.State is ServiceCardState.Unknown or ServiceCardState.Suggested)
        .Select(s => $"{s.Name} is {s.State.ToString().ToLowerInvariant()} and will not be assessed.")
        .ToArray();
}

/// <summary>O01 state. Progress is shown only when the host reports a measurable percentage;
/// otherwise the known group state and elapsed time are shown.</summary>
public sealed class AssessmentProgressViewModel
{
    public string RunId { get; set; } = string.Empty;
    public AssessmentStatus Status { get; set; } = AssessmentStatus.NotStarted;
    public double? Progress { get; set; }
    public TimeSpan? Elapsed { get; set; }
    public IReadOnlyList<AssessmentGroup> Groups { get; set; } = Array.Empty<AssessmentGroup>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public bool HasResults { get; set; }

    public bool IsTerminal => Status is AssessmentStatus.Completed or AssessmentStatus.Failed or AssessmentStatus.Cancelled;
    public bool ShowPercentage => Progress.HasValue;
    public int CompletedGroups => Groups.Count(g => g.Status == ExecutionStatus.Completed);
    public bool CanCancel => !IsTerminal;

    public void Apply(AssessmentProgress progress)
    {
        RunId = progress.AssessmentId;
        Status = progress.Status;
        Progress = progress.Progress;
        Elapsed = progress.Elapsed;
        Groups = progress.Groups;
        Errors = progress.Errors;
        HasResults = progress.HasResults;
    }
}

/// <summary>P01 state: severity counts stay separate from coverage, and an active run is
/// surfaced above the latest completed result.</summary>
public sealed class OverviewViewModel
{
    public AssessmentProgress? ActiveRun { get; set; }
    public AssessmentProgress? LatestRun { get; set; }
    public IReadOnlyDictionary<string, int> SeverityCounts { get; set; } = new Dictionary<string, int>();
    public int CompleteGroups { get; set; }
    public int TotalGroups { get; set; }
    public IReadOnlyList<string> PriorityActions { get; set; } = Array.Empty<string>();

    public bool HasActiveRun => ActiveRun is { Status: AssessmentStatus.InProgress };
    public string CoverageLabel => TotalGroups == 0 ? "No coverage yet" : $"{CompleteGroups} of {TotalGroups} groups complete";
    public int SeverityCount(string severity) => SeverityCounts.TryGetValue(severity, out var count) ? count : 0;
}

/// <summary>P04 state: latest, active and historical runs, each keeping its own identity.</summary>
public sealed class AssessmentsViewModel
{
    public AssessmentProgress? ActiveRun { get; set; }
    public IReadOnlyList<AssessmentProgress> History { get; set; } = Array.Empty<AssessmentProgress>();
    public AssessmentProgress? Latest => History.FirstOrDefault();

    public IReadOnlyList<AssessmentProgress> Filtered(string? search) =>
        string.IsNullOrWhiteSpace(search) ? History
        : History.Where(h => h.AssessmentId.Contains(search, StringComparison.OrdinalIgnoreCase)
            || h.OrganisationName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
}
