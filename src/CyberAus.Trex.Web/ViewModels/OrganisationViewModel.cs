namespace CyberAus.Trex.Web.ViewModels;

public sealed record ValidationError(string Field, string Message);

public enum ServiceCardState { Ready, Suggested, Optional, Unknown }

/// <summary>W01 state. Derived values mirror the shared organisation rules; validation runs
/// before any save reaches the server.</summary>
public sealed class OrganisationViewModel
{
    public string OrganisationName { get; set; } = string.Empty;
    public string BusinessEmail { get; set; } = string.Empty;
    public string? Website { get; set; }
    public bool HasWebsite { get; set; }
    public bool IsBusy { get; set; }
    public IReadOnlyList<ValidationError> ValidationErrors => Validate();

    public string EmailDomain
    {
        get
        {
            var at = BusinessEmail?.LastIndexOf('@') ?? -1;
            return at < 0 ? string.Empty : BusinessEmail[(at + 1)..].ToLowerInvariant();
        }
    }

    public string? SuggestedWebsite => EmailDomain.Length == 0 ? null : $"https://{EmailDomain}";

    public string? WebsiteDomain
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Website))
            {
                return null;
            }

            var text = Website.Trim();
            if (!text.Contains("://", StringComparison.Ordinal))
            {
                text = "https://" + text;
            }

            return Uri.TryCreate(text, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && uri.UserInfo.Length == 0 && uri.Host.Contains('.')
                ? uri.Host : null;
        }
    }

    public bool IsValid => ValidationErrors.Count == 0;
    public bool CanContinue => IsValid && !IsBusy;

    public void AcceptSuggestion()
    {
        if (SuggestedWebsite is not null)
        {
            Website = SuggestedWebsite;
            HasWebsite = true;
        }
    }

    public IReadOnlyList<ValidationError> Validate()
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(OrganisationName))
        {
            errors.Add(new ValidationError("OrganisationName", "Organisation name is required."));
        }

        if (!IsValidEmail(BusinessEmail))
        {
            errors.Add(new ValidationError("BusinessEmail", "Business email is not a valid address."));
        }

        if (HasWebsite && WebsiteDomain is null)
        {
            errors.Add(new ValidationError("Website", "Website must be an http or https address without credentials."));
        }

        return errors;
    }

    private static bool IsValidEmail(string? email) =>
        email is not null && email.Contains('@') && email.Split('@').Length == 2
        && email.Split('@')[0].Length > 0 && email.Split('@')[1].Contains('.');
}

public sealed class ServiceCardViewModel
{
    public string Name { get; set; } = string.Empty;
    public ServiceCardState State { get; set; } = ServiceCardState.Unknown;
    public string Source { get; set; } = string.Empty;
    public bool Included { get; set; }
    public bool Deferred { get; set; }

    public void Confirm()
    {
        if (State is ServiceCardState.Suggested or ServiceCardState.Optional)
        {
            State = ServiceCardState.Ready;
            Included = true;
            Deferred = false;
        }
    }

    public void Defer()
    {
        Deferred = true;
        Included = false;
    }
}

public sealed class InfrastructureViewModel
{
    public string OrganisationName { get; set; } = string.Empty;
    public IReadOnlyList<ServiceCardViewModel> Services { get; set; } = Array.Empty<ServiceCardViewModel>();
    public int ReadyCount => Services.Count(s => s.State == ServiceCardState.Ready);
    public int SuggestedCount => Services.Count(s => s.State == ServiceCardState.Suggested);
    public int UnknownCount => Services.Count(s => s.State == ServiceCardState.Unknown);
}
