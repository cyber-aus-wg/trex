namespace CyberAus.Trex.Web.ViewModels;

public sealed class ServiceSelectionViewModel
{
    public string Search { get; set; } = string.Empty;
    public IReadOnlyList<ServiceCardViewModel> Available { get; set; } = Array.Empty<ServiceCardViewModel>();
    public IReadOnlyList<ServiceCardViewModel> Filtered => string.IsNullOrWhiteSpace(Search)
        ? Available
        : Available.Where(s => s.Name.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToArray();
}

public sealed class ServiceConfigurationViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Account { get; set; } = string.Empty;
    public bool Included { get; set; } = true;
    public bool IsValid => Name.Length > 0 && Account.Length > 0;
}

public sealed class ConnectionViewModel
{
    public string Provider { get; set; } = string.Empty;
    public IReadOnlyList<string> RequiredPermissions { get; set; } = Array.Empty<string>();
}

public sealed class ScopeViewModel
{
    public IReadOnlyList<string> SelectedResources { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Exclusions { get; set; } = Array.Empty<string>();
}

public sealed class EvidenceViewModel
{
    public string RequirementId { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ComponentName { get; set; } = string.Empty;
    public string RunId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class ExportViewModel
{
    public string RunId { get; set; } = string.Empty;
    public string Format { get; set; } = "HdfJson";
    public bool IncludeEvidence { get; set; }
    public IReadOnlyList<string> SupportedFormats { get; set; } = new[] { "HdfJson", "Html", "Csv", "Pdf", "RemediationCsv" };
    public bool EvidenceSupported => Format is "HdfJson" or "Html" or "Csv";
}

public sealed class ConfirmationViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Effect { get; set; } = string.Empty;
    public bool Confirmed { get; set; }
}
