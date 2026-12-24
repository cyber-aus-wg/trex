namespace CyberAus.Trex;

/// <summary>
/// Represents individual requirement changes across results.
/// </summary>
public class HdfRequirementChangeEvent : HdfDocument
{
    /// <summary>
    /// The change event name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The change event description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The change events.
    /// </summary>
    public List<HdfRequirementChange> Changes { get; set; } = new();
}

/// <summary>
/// Represents an individual requirement change.
/// </summary>
public class HdfRequirementChange
{
    /// <summary>
    /// The change identifier.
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
    /// The change type.
    /// </summary>
    public RequirementChangeType ChangeType { get; set; }

    /// <summary>
    /// The change description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The change date.
    /// </summary>
    public DateTimeOffset Date { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Types of requirement changes.
/// </summary>
public enum RequirementChangeType
{
    New,
    Absent,
    Updated,
    Fixed,
    Regressed
}
