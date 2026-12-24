namespace CyberAus.Trex;

/// <summary>
/// Represents a plan with applicable baselines and system components.
/// </summary>
public class HdfPlan : HdfDocument
{
    /// <summary>
    /// The plan name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The plan description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The applicable baselines.
    /// </summary>
    public List<HdfBaselineReference> Baselines { get; set; } = new();

    /// <summary>
    /// The system components.
    /// </summary>
    public List<HdfComponent> Components { get; set; } = new();

    /// <summary>
    /// The scope.
    /// </summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>
    /// The exclusions.
    /// </summary>
    public List<string> Exclusions { get; set; } = new();
}

/// <summary>
/// Represents a reference to a baseline in a plan.
/// </summary>
public class HdfBaselineReference
{
    /// <summary>
    /// The baseline identifier.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// The baseline name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Whether this baseline is fully applicable.
    /// </summary>
    public bool IsFullyApplicable { get; set; } = true;
}
