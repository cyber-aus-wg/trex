using System.Security.Claims;

namespace CyberAus.Trex;

/// <summary>Durable storage for the single saved configuration.</summary>
public interface IConfigurationProvider
{
    /// <summary>Returns null when nothing has been saved.</summary>
    Task<Configuration?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the saved configuration. An invalid replacement leaves the old one intact.</summary>
    Task SaveAsync(Configuration configuration, CancellationToken cancellationToken = default);

    /// <summary>Returns false when nothing was saved.</summary>
    Task<bool> DeleteAsync(CancellationToken cancellationToken = default);
}

/// <summary>The stored configuration could not be read or written.</summary>
public sealed class ConfigurationStoreException : Exception
{
    public ConfigurationStoreException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Implemented by 201.</summary>
public interface IToolchainVerifier
{
    Task<IReadOnlyList<ToolReadiness>> VerifyAsync(
        Configuration configuration, IProgress<ToolReadiness>? progress = null, CancellationToken cancellationToken = default);
}

/// <summary>Implemented by 201.</summary>
public interface IToolRunner
{
    Task<ToolExecution> ExecuteAsync(
        ToolConfiguration tool, IProgress<ToolExecution>? progress = null, CancellationToken cancellationToken = default);
}

/// <summary>Implemented by 202. Cancel through the token.</summary>
public interface IAssessmentCoordinator
{
    Task<AssessmentProgress> RunAsync(
        Configuration configuration, IProgress<AssessmentProgress>? progress = null, CancellationToken cancellationToken = default);
}

/// <summary>Retains original tool outputs unchanged (RT04). Implemented by 201.</summary>
public interface IEvidenceStore
{
    Task<string> SaveAsync(string assessmentId, string toolName, Stream content, CancellationToken cancellationToken = default);
    Task<Stream> OpenAsync(string evidenceReference, CancellationToken cancellationToken = default);
}

/// <summary>Historical lookup (RT04). Implemented by 203. Records do not change when settings do.</summary>
public interface IAssessmentHistory
{
    Task<IReadOnlyList<AssessmentProgress>> ListAsync(CancellationToken cancellationToken = default);
    Task<AssessmentProgress?> FindAsync(string assessmentId, CancellationToken cancellationToken = default);
}

public sealed class AssessmentProgress
{
    public string AssessmentId { get; set; } = string.Empty;
    public string OrganisationName { get; set; } = string.Empty;
    public AssessmentStatus Status { get; set; } = AssessmentStatus.NotStarted;
    public DateTimeOffset? StartedAt { get; set; }
    public TimeSpan? Elapsed { get; set; }

    /// <summary>Null when progress cannot be measured (RT06).</summary>
    public double? Progress { get; set; }

    public List<AssessmentGroup> Groups { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public bool HasResults { get; set; }
}

public sealed class AssessmentGroup
{
    public string Name { get; set; } = string.Empty;
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;
    public List<ToolExecution> Tools { get; set; } = new();
    public string? Message { get; set; }
}
