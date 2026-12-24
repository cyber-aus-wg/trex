namespace CyberAus.Trex;

/// <summary>
/// Represents the organisation configuration.
/// </summary>
public class Organisation
{
    /// <summary>
    /// The organisation name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The business email address.
    /// </summary>
    public string BusinessEmail { get; set; } = string.Empty;

    /// <summary>
    /// The website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Whether the organisation has a website.
    /// </summary>
    public bool HasWebsite => !string.IsNullOrEmpty(Website);

    /// <summary>
    /// The email domain derived from the business email.
    /// </summary>
    public string EmailDomain => BusinessEmail.Contains('@') ? BusinessEmail.Split('@')[1] : string.Empty;

    /// <summary>
    /// The website domain derived from the website.
    /// </summary>
    public string? WebsiteDomain => Website?.Contains("://") == true ? Website.Split("://")[1].Split('/')[0] : null;

    /// <summary>
    /// Validates the organisation configuration.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Name))
                return false;

            if (!IsValidEmail(BusinessEmail))
                return false;

            return true;
        }
    }

    /// <summary>
    /// Validates the email address format.
    /// </summary>
    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var emailRegex = new System.Text.RegularExpressions.Regex(
            @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");

        return emailRegex.IsMatch(email);
    }
}

/// <summary>
/// Represents the infrastructure configuration.
/// </summary>
public class Infrastructure
{
    /// <summary>
    /// The services.
    /// </summary>
    public List<ServiceConfiguration> Services { get; set; } = new();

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
/// Represents a service configuration.
/// </summary>
public class ServiceConfiguration
{
    /// <summary>
    /// The service name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The service description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The service icon.
    /// </summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// Whether the service is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Whether the service is connected.
    /// </summary>
    public bool IsConnected { get; set; } = false;

    /// <summary>
    /// The service status.
    /// </summary>
    public ServiceStatus Status { get; set; } = ServiceStatus.Unknown;

    /// <summary>
    /// The status message.
    /// </summary>
    public string? StatusMessage { get; set; }

    /// <summary>
    /// The action text.
    /// </summary>
    public string ActionText { get; set; } = string.Empty;

    /// <summary>
    /// The service ID.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();
}

/// <summary>
/// Represents the full configuration for an assessment.
/// </summary>
public class Configuration
{
    /// <summary>
    /// The organisation.
    /// </summary>
    public Organisation Organisation { get; set; } = new();

    /// <summary>
    /// The infrastructure.
    /// </summary>
    public Infrastructure Infrastructure { get; set; } = new();

    /// <summary>
    /// The tool configurations.
    /// </summary>
    public Dictionary<string, ToolConfiguration> ToolConfigurations { get; set; } = new();

    /// <summary>
    /// Validates the configuration.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (Organisation == null)
                return false;

            if (!Organisation.IsValid)
                return false;

            if (string.IsNullOrWhiteSpace(Infrastructure.Scope))
                return false;

            foreach (var toolConfig in ToolConfigurations.Values)
            {
                if (!toolConfig.IsValid)
                    return false;
            }

            return true;
        }
    }
}
