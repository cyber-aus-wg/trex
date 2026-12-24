using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CyberAus.Trex;

/// <summary>The organisation being assessed (FR02, FR03).</summary>
public sealed class Organisation
{
    [Required(ErrorMessage = "Organisation name is required.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Business email is required.")]
    [RegularExpression(@"^[A-Za-z0-9._%+'-]+@([A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}$",
        ErrorMessage = "Business email is not a valid address.")]
    public string BusinessEmail { get; set; } = string.Empty;

    /// <summary>The operator's final choice, with or without a scheme. Null means no website.</summary>
    public string? Website { get; set; }

    [JsonIgnore]
    public bool HasWebsite => !string.IsNullOrWhiteSpace(Website);

    [JsonIgnore]
    public string EmailDomain
    {
        get
        {
            var at = BusinessEmail?.LastIndexOf('@') ?? -1;
            return at < 0 ? string.Empty : BusinessEmail!.Substring(at + 1).ToLowerInvariant();
        }
    }

    /// <summary>A suggestion only. It is never saved unless the operator accepts it into <see cref="Website"/>.</summary>
    [JsonIgnore]
    public string? SuggestedWebsite => EmailDomain.Length == 0 ? null : $"https://{EmailDomain}";

    /// <summary>The host of <see cref="Website"/>, or null when it is absent or not a web address.</summary>
    [JsonIgnore]
    public string? WebsiteDomain
    {
        get
        {
            if (!HasWebsite)
            {
                return null;
            }

            var text = Website!.Trim();
            if (text.IndexOf("://", StringComparison.Ordinal) < 0)
            {
                text = "https://" + text;
            }

            return Uri.TryCreate(text, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && uri.UserInfo.Length == 0
                && uri.Host.IndexOf('.') > 0
                    ? uri.Host
                    : null;
        }
    }
}

/// <summary>A service the operator chose to include or defer.</summary>
public sealed class ServiceConfiguration
{
    [Required(ErrorMessage = "Service id is required.")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required(ErrorMessage = "Service name is required.")]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;
}

/// <summary>The reviewed services, scope and exclusions.</summary>
public sealed class Infrastructure
{
    public List<ServiceConfiguration> Services { get; set; } = new();

    [Required(ErrorMessage = "Scope is required.")]
    public string Scope { get; set; } = string.Empty;

    public List<string> Exclusions { get; set; } = new();
}

/// <summary>The saved settings needed to repeat an assessment (FR07). Holds no runtime state.</summary>
public sealed class Configuration
{
    public Organisation Organisation { get; set; } = new();

    public Infrastructure Infrastructure { get; set; } = new();

    /// <summary>Keyed by tool name.</summary>
    public Dictionary<string, ToolConfiguration> ToolConfigurations { get; set; } = new();

    public IReadOnlyList<ConfigurationError> Validate() => ConfigurationValidator.Check(this);

    [JsonIgnore]
    public bool IsValid => Validate().Count == 0;
}

public sealed class ConfigurationError
{
    public ConfigurationError(string path, string message)
    {
        Path = path;
        Message = message;
    }

    public string Path { get; }
    public string Message { get; }
    public override string ToString() => $"{Path}: {Message}";
}
