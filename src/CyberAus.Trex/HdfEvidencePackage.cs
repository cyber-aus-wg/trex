namespace CyberAus.Trex;

/// <summary>
/// Represents references to related assessment documents.
/// </summary>
public class HdfEvidencePackage : HdfDocument
{
    /// <summary>
    /// The evidence package name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The evidence package description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The system references.
    /// </summary>
    public List<HdfDocumentReference> SystemReferences { get; set; } = new();

    /// <summary>
    /// The baseline references.
    /// </summary>
    public List<HdfDocumentReference> BaselineReferences { get; set; } = new();

    /// <summary>
    /// The plan references.
    /// </summary>
    public List<HdfDocumentReference> PlanReferences { get; set; } = new();

    /// <summary>
    /// The results references.
    /// </summary>
    public List<HdfDocumentReference> ResultsReferences { get; set; } = new();

    /// <summary>
    /// The amendments references.
    /// </summary>
    public List<HdfDocumentReference> AmendmentsReferences { get; set; } = new();
}

/// <summary>
/// Represents a reference to a related document.
/// </summary>
public class HdfDocumentReference
{
    /// <summary>
    /// The document identifier.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// The document type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The document name.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
