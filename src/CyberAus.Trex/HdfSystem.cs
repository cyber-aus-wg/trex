namespace CyberAus.Trex;

/// <summary>
/// Represents a system boundary with components and their relationships.
/// </summary>
public class HdfSystem : HdfDocument
{
    /// <summary>
    /// The system name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The system description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The system components.
    /// </summary>
    public List<HdfComponent> Components { get; set; } = new();

    /// <summary>
    /// The system relationships.
    /// </summary>
    public List<HdfRelationship> Relationships { get; set; } = new();
}

/// <summary>
/// Represents a component within a system.
/// </summary>
public class HdfComponent
{
    /// <summary>
    /// The component identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The component name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The component type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The component description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The component properties.
    /// </summary>
    public Dictionary<string, string> Properties { get; set; } = new();

    /// <summary>
    /// The component relationships.
    /// </summary>
    public List<HdfRelationship> Relationships { get; set; } = new();
}

/// <summary>
/// Represents a relationship between components.
/// </summary>
public class HdfRelationship
{
    /// <summary>
    /// The source component ID.
    /// </summary>
    public string SourceId { get; set; } = string.Empty;

    /// <summary>
    /// The target component ID.
    /// </summary>
    public string TargetId { get; set; } = string.Empty;

    /// <summary>
    /// The relationship type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The relationship description.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
