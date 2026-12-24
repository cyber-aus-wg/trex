namespace CyberAus.Trex;

/// <summary>
/// Represents a tool configuration.
/// </summary>
public class ToolConfiguration
{
    /// <summary>
    /// The tool name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The tool description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The tool version.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// The tool status.
    /// </summary>
    public ToolStatus Status { get; set; } = ToolStatus.Unknown;

    /// <summary>
    /// Whether the tool is installed.
    /// </summary>
    public bool IsInstalled { get; set; } = false;

    /// <summary>
    /// Whether the tool is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Whether the tool is configured.
    /// </summary>
    public bool IsConfigured { get; set; } = false;

    /// <summary>
    /// The last checked at.
    /// </summary>
    public DateTimeOffset? LastCheckedAt { get; set; }

    /// <summary>
    /// The diagnostic message.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// The documentation URL.
    /// </summary>
    public string? DocumentationUrl { get; set; }

    /// <summary>
    /// The tool settings.
    /// </summary>
    public Dictionary<string, string> Settings { get; set; } = new();

    /// <summary>
    /// Validates the tool configuration.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Name))
                return false;

            if (!IsEnabled)
                return true;

            if (!IsInstalled)
                return false;

            if (!IsConfigured)
                return false;

            return true;
        }
    }
}

/// <summary>
/// Represents a tool execution.
/// </summary>
public class ToolExecution
{
    /// <summary>
    /// The tool name.
    /// </summary>
    public string ToolName { get; set; } = string.Empty;

    /// <summary>
    /// The execution status.
    /// </summary>
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;

    /// <summary>
    /// The start time.
    /// </summary>
    public DateTimeOffset StartTime { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The end time.
    /// </summary>
    public DateTimeOffset? EndTime { get; set; }

    /// <summary>
    /// The elapsed time.
    /// </summary>
    public TimeSpan Elapsed => EndTime.HasValue ? EndTime.Value - StartTime : TimeSpan.Zero;

    /// <summary>
    /// The output.
    /// </summary>
    public string Output { get; set; } = string.Empty;

    /// <summary>
    /// The errors.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// The evidence.
    /// </summary>
    public string Evidence { get; set; } = string.Empty;

    /// <summary>
    /// The execution outcome.
    /// </summary>
    public string Outcome { get; set; } = string.Empty;

    /// <summary>
    /// The progress percentage.
    /// </summary>
    public double? Progress { get; set; }

    /// <summary>
    /// The cancellation token.
    /// </summary>
    public CancellationToken CancellationToken { get; set; } = CancellationToken.None;

    /// <summary>
    /// Validates the tool execution.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ToolName))
                return false;

            if (Status == ExecutionStatus.Failed && string.IsNullOrWhiteSpace(Output))
                return false;

            return true;
        }
    }
}

/// <summary>
/// Represents a tool chain.
/// </summary>
public class ToolChain
{
    /// <summary>
    /// The tool configurations.
    /// </summary>
    public Dictionary<string, ToolConfiguration> Tools { get; set; } = new();

    /// <summary>
    /// The dependencies.
    /// </summary>
    public Dictionary<string, List<string>> Dependencies { get; set; } = new();

    /// <summary>
    /// The execution order.
    /// </summary>
    public List<string> ExecutionOrder { get; set; } = new();

    /// <summary>
    /// Validates the tool chain.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (Tools.Count == 0)
                return false;

            foreach (var tool in Tools.Values)
            {
                if (!tool.IsValid)
                    return false;
            }

            return true;
        }
    }
}
