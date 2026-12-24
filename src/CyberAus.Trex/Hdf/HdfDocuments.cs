namespace CyberAus.Trex.Hdf;

public enum HdfDocumentType
{
    Results, Baseline, System, Plan, Amendments, EvidencePackage, Comparison, RequirementChangeEvent
}

/// <summary>A schema failure. It names the location and rule, never the offending value.</summary>
public sealed class HdfValidationError
{
    public HdfValidationError(string instanceLocation, string message)
    {
        InstanceLocation = instanceLocation;
        Message = message;
    }

    public string InstanceLocation { get; }
    public string Message { get; }
    public override string ToString() => $"{(InstanceLocation.Length == 0 ? "#" : InstanceLocation)}: {Message}";
}

public sealed class HdfValidationResult
{
    public HdfValidationResult(IReadOnlyList<HdfValidationError> errors) => Errors = errors;
    public IReadOnlyList<HdfValidationError> Errors { get; }
    public bool IsValid => Errors.Count == 0;
}

public sealed class HdfValidationException : Exception
{
    public HdfValidationException(HdfDocumentType documentType, IReadOnlyList<HdfValidationError> errors)
        : base($"Invalid HDF {documentType} document. {string.Join("; ", errors.Take(5))}")
    {
        DocumentType = documentType;
        Errors = errors;
    }

    public HdfDocumentType DocumentType { get; }
    public IReadOnlyList<HdfValidationError> Errors { get; }
}
