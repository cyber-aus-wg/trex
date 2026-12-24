namespace CyberAus.Trex;

/// <summary>
/// Base class for all HDF document types.
/// </summary>
public abstract class HdfDocument
{
    /// <summary>
    /// The document type identifier.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The document version.
    /// </summary>
    public string Version { get; set; } = "3.9";

    /// <summary>
    /// The document schema release.
    /// </summary>
    public string SchemaRelease { get; set; } = "1.0.0";

    /// <summary>
    /// The source of the document.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// The licence of the document.
    /// </summary>
    public string Licence { get; set; } = "MIT";

    /// <summary>
    /// The creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The modification timestamp.
    /// </summary>
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The document identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();
}
