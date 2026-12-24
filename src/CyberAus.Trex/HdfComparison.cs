namespace CyberAus.Trex;

/// <summary>
/// Represents differences between comparable HDF documents.
/// </summary>
public class HdfComparison : HdfDocument
{
    /// <summary>
    /// The comparison name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The comparison description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The source document identifier.
    /// </summary>
    public string SourceId { get; set; } = string.Empty;

    /// <summary>
    /// The target document identifier.
    /// </summary>
    public string TargetId { get; set; } = string.Empty;

    /// <summary>
    /// The system comparisons.
    /// </summary>
    public List<HdfComparisonItem> SystemComparisons { get; set; } = new();

    /// <summary>
    /// The baseline comparisons.
    /// </summary>
    public List<HdfComparisonItem> BaselineComparisons { get; set; } = new();

    /// <summary>
    /// The results comparisons.
    /// </summary>
    public List<HdfComparisonItem> ResultsComparisons { get; set; } = new();
}

/// <summary>
/// Represents a comparison item.
/// </summary>
public class HdfComparisonItem
{
    /// <summary>
    /// The comparison identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The comparison type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The source value.
    /// </summary>
    public string SourceValue { get; set; } = string.Empty;

    /// <summary>
    /// The target value.
    /// </summary>
    public string TargetValue { get; set; } = string.Empty;

    /// <summary>
    /// The comparison description.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
