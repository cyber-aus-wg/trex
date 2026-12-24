namespace CyberAus.Trex;

/// <summary>
/// Represents a baseline with requirements, severity, checks, corrective guidance and framework references.
/// </summary>
public class HdfBaseline : HdfDocument
{
    /// <summary>
    /// The baseline name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The baseline description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The framework references.
    /// </summary>
    public List<string> FrameworkReferences { get; set; } = new();

    /// <summary>
    /// The requirements.
    /// </summary>
    public List<HdfRequirement> Requirements { get; set; } = new();
}

/// <summary>
/// Represents a requirement within a baseline.
/// </summary>
public class HdfRequirement
{
    /// <summary>
    /// The requirement identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The requirement name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The requirement description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The severity level.
    /// </summary>
    public Severity Severity { get; set; } = Severity.Medium;

    /// <summary>
    /// The corrective guidance.
    /// </summary>
    public string CorrectiveGuidance { get; set; } = string.Empty;

    /// <summary>
    /// The framework references.
    /// </summary>
    public List<string> FrameworkReferences { get; set; } = new();

    /// <summary>
    /// Whether this requirement is a control.
    /// </summary>
    public bool IsControl { get; set; }
}
