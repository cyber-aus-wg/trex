namespace CyberAus.Trex;

/// <summary>
/// Interface for configuration providers.
/// </summary>
public interface IConfigurationProvider
{
    /// <summary>
    /// Loads the configuration from the store.
    /// </summary>
    Task<Configuration> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the configuration to the store.
    /// </summary>
    Task SaveAsync(Configuration configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the configuration from the store.
    /// </summary>
    Task DeleteAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for tool execution services.
/// </summary>
public interface IToolExecutionService
{
    /// <summary>
    /// Executes a tool with the given configuration.
    /// </summary>
    Task<ToolExecution> ExecuteAsync(ToolConfiguration toolConfiguration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels the current execution.
    /// </summary>
    Task CancelAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for assessment coordinators.
/// </summary>
public interface IAssessmentCoordinator
{
    /// <summary>
    /// Starts a new assessment.
    /// </summary>
    Task<AssessmentStatus> StartAsync(Configuration configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the current progress.
    /// </summary>
    Task<AssessmentProgress> GetProgressAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels the current assessment.
    /// </summary>
    Task CancelAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents assessment progress.
/// </summary>
public class AssessmentProgress
{
    /// <summary>
    /// The assessment ID.
    /// </summary>
    public string AssessmentId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The organisation name.
    /// </summary>
    public string OrganisationName { get; set; } = string.Empty;

    /// <summary>
    /// The assessment status.
    /// </summary>
    public AssessmentStatus Status { get; set; } = AssessmentStatus.NotStarted;

    /// <summary>
    /// The start time.
    /// </summary>
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The elapsed time.
    /// </summary>
    public TimeSpan Elapsed { get; set; }

    /// <summary>
    /// The progress percentage.
    /// </summary>
    public double? Progress { get; set; }

    /// <summary>
    /// The completed groups.
    /// </summary>
    public List<AssessmentGroup> Groups { get; set; } = new();

    /// <summary>
    /// The errors.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Whether cancellation is available.
    /// </summary>
    public bool CanCancel { get; set; } = true;

    /// <summary>
    /// Whether results are available.
    /// </summary>
    public bool HasResults { get; set; } = false;
}

/// <summary>
/// Represents an assessment group.
/// </summary>
public class AssessmentGroup
{
    /// <summary>
    /// The group name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The group status.
    /// </summary>
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;

    /// <summary>
    /// The start time.
    /// </summary>
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>
    /// The end time.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// The progress.
    /// </summary>
    public double? Progress { get; set; }

    /// <summary>
    /// The tools.
    /// </summary>
    public List<ToolExecution> Tools { get; set; } = new();

    /// <summary>
    /// The message.
    /// </summary>
    public string? Message { get; set; }
}
