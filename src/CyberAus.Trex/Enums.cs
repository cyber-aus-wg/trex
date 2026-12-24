namespace CyberAus.Trex;

/// <summary>
/// Severity levels for assessment findings.
/// </summary>
public enum Severity
{
    Critical,
    High,
    Medium,
    Low,
    Informational
}

/// <summary>
/// Assessment status values.
/// </summary>
public enum AssessmentStatus
{
    NotStarted,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// Execution status for tool runs.
/// </summary>
public enum ExecutionStatus
{
    NotStarted,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// Tool readiness status.
/// </summary>
public enum ToolStatus
{
    Ready,
    Suggested,
    Optional,
    Unknown,
    Disabled,
    MissingDependency,
    Misconfigured
}

/// <summary>
/// Service setup state.
/// </summary>
public enum ServiceStatus
{
    Ready,
    Suggested,
    Optional,
    Unknown
}

/// <summary>
/// Coverage status for an asset.
/// </summary>
public enum CoverageStatus
{
    Complete,
    Partial,
    None
}
