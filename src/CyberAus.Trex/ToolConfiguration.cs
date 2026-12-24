using System.Text.Json.Serialization;

namespace CyberAus.Trex;

/// <summary>How the operator wants a tool used. Readiness is runtime state: see <see cref="ToolReadiness"/>.</summary>
public sealed class ToolConfiguration
{
    public string Name { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    /// <summary>Ordinary, non-secret settings.</summary>
    public Dictionary<string, string> Settings { get; set; } = new();

    /// <summary>Where to find each secret, as <c>env:NAME</c> or <c>file:/path</c>. Never the secret itself.</summary>
    public Dictionary<string, string> SecretReferences { get; set; } = new();

    public IReadOnlyList<ConfigurationError> Validate()
    {
        var errors = new List<ConfigurationError>();
        ConfigurationValidator.Tool(this, string.Empty, errors);
        return errors;
    }

    [JsonIgnore]
    public bool IsValid => Validate().Count == 0;
}

/// <summary>What a toolchain check found. Produced by 201.</summary>
public sealed class ToolReadiness
{
    public string Name { get; set; } = string.Empty;
    public ToolStatus Status { get; set; } = ToolStatus.Unknown;
    public string? Version { get; set; }
    public string? Message { get; set; }
    public string? DocumentationUrl { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
}

/// <summary>One run of one tool and its evidence.</summary>
public sealed class ToolExecution
{
    public string ToolName { get; set; } = string.Empty;
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string Output { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();

    /// <summary>Identifier of the retained native output in the evidence store.</summary>
    public string? EvidenceReference { get; set; }

    /// <summary>Null when progress cannot be measured (RT06).</summary>
    public double? Progress { get; set; }

    [JsonIgnore]
    public TimeSpan? Elapsed => EndedAt - StartedAt;

    public IReadOnlyList<ConfigurationError> Validate() => ConfigurationValidator.Check(this);

    [JsonIgnore]
    public bool IsValid => Validate().Count == 0;
}

/// <summary>The configured tools, their dependencies and the order to run them.</summary>
public sealed class ToolChain
{
    public Dictionary<string, ToolConfiguration> Tools { get; set; } = new();
    public Dictionary<string, List<string>> Dependencies { get; set; } = new();
    public List<string> ExecutionOrder { get; set; } = new();

    public IReadOnlyList<ConfigurationError> Validate() => ConfigurationValidator.Check(this);

    [JsonIgnore]
    public bool IsValid => Validate().Count == 0;
}
