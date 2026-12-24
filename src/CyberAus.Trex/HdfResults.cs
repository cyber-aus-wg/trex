namespace CyberAus.Trex;

/// <summary>
/// Represents evaluated requirements, individual results, target information and timing.
/// </summary>
public class HdfResults : HdfDocument
{
    /// <summary>
    /// The results name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The results description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The target information.
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// The start time.
    /// </summary>
    public DateTimeOffset StartTime { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The end time.
    /// </summary>
    public DateTimeOffset? EndTime { get; set; }

    /// <summary>
    /// The results.
    /// </summary>
    public List<HdfResult> Results { get; set; } = new();
}

/// <summary>
/// Represents an individual result.
/// </summary>
public class HdfResult
{
    /// <summary>
    /// The result identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The requirement identifier.
    /// </summary>
    public string RequirementId { get; set; } = string.Empty;

    /// <summary>
    /// The requirement name.
    /// </summary>
    public string RequirementName { get; set; } = string.Empty;

    /// <summary>
    /// The result status.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// The severity.
    /// </summary>
    public Severity Severity { get; set; } = Severity.Medium;

    /// <summary>
    /// The evidence.
    /// </summary>
    public string Evidence { get; set; } = string.Empty;

    /// <summary>
    /// The corrective guidance.
    /// </summary>
    public string CorrectiveGuidance { get; set; } = string.Empty;

    /// <summary>
    /// The framework references.
    /// </summary>
    public List<string> FrameworkReferences { get; set; } = new();

    /// <summary>
    /// The affected components.
    /// </summary>
    public List<string> AffectedComponents { get; set; } = new();
}
