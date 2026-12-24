using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace CyberAus.Trex;

/// <summary>Data Annotations for single fields, plus the invariants they cannot express.</summary>
internal static class ConfigurationValidator
{
    private static readonly Regex SecretName = new(
        "password|passwd|secret|token|api[-_]?key|private[-_]?key|credential|connection[-_]?string",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex SecretReference = new(@"^(env:[A-Za-z_][A-Za-z0-9_]*|file:.+)$");

    public static List<ConfigurationError> Check(Configuration configuration)
    {
        var errors = new List<ConfigurationError>();

        if (configuration.Organisation is { } organisation)
        {
            Annotations(organisation, "Organisation", errors);
            if (organisation.HasWebsite && organisation.WebsiteDomain is null)
            {
                errors.Add(new("Organisation.Website", "Website must be an http or https address without credentials."));
            }
        }
        else
        {
            errors.Add(new("Organisation", "Organisation is required."));
        }

        Check(configuration.Infrastructure, errors);

        if (configuration.ToolConfigurations is null)
        {
            errors.Add(new("ToolConfigurations", "Tool configurations cannot be null."));
        }
        else
        {
            Tools(configuration.ToolConfigurations, "ToolConfigurations", errors);
        }

        return errors;
    }

    private static void Check(Infrastructure? infrastructure, List<ConfigurationError> errors)
    {
        if (infrastructure is null)
        {
            errors.Add(new("Infrastructure", "Infrastructure is required."));
            return;
        }

        Annotations(infrastructure, "Infrastructure", errors);

        var exclusions = infrastructure.Exclusions;
        if (exclusions is null)
        {
            errors.Add(new("Infrastructure.Exclusions", "Exclusions cannot be null."));
        }
        else
        {
            for (var i = 0; i < exclusions.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(exclusions[i]))
                {
                    errors.Add(new($"Infrastructure.Exclusions[{i}]", "An exclusion cannot be blank."));
                }
            }
        }

        if (infrastructure.Services is null)
        {
            errors.Add(new("Infrastructure.Services", "Services cannot be null."));
            return;
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < infrastructure.Services.Count; i++)
        {
            var path = $"Infrastructure.Services[{i}]";
            if (infrastructure.Services[i] is not { } service)
            {
                errors.Add(new(path, "A service cannot be null."));
                continue;
            }

            Annotations(service, path, errors);
            if (!string.IsNullOrWhiteSpace(service.Id) && !ids.Add(service.Id))
            {
                errors.Add(new($"{path}.Id", "Service ids must be unique."));
            }
        }
    }

    public static void Tools(Dictionary<string, ToolConfiguration> tools, string path, List<ConfigurationError> errors)
    {
        foreach (var pair in tools)
        {
            var toolPath = $"{path}[{pair.Key}]";
            if (pair.Value is null)
            {
                errors.Add(new(toolPath, "A tool configuration cannot be null."));
                continue;
            }

            if (pair.Key != pair.Value.Name)
            {
                errors.Add(new(toolPath, "The key must equal the tool name."));
            }

            Tool(pair.Value, toolPath + ".", errors);
        }
    }

    public static void Tool(ToolConfiguration tool, string prefix, List<ConfigurationError> errors)
    {
        if (string.IsNullOrWhiteSpace(tool.Name))
        {
            errors.Add(new($"{prefix}Name", "Tool name is required."));
        }

        if (tool.Settings is null)
        {
            errors.Add(new($"{prefix}Settings", "Settings cannot be null."));
        }
        else
        {
            foreach (var setting in tool.Settings)
            {
                if (setting.Value is null)
                {
                    errors.Add(new($"{prefix}Settings[{setting.Key}]", "A setting cannot be null."));
                }
                else if (SecretName.IsMatch(setting.Key))
                {
                    errors.Add(new($"{prefix}Settings[{setting.Key}]", "Secrets belong in SecretReferences."));
                }
            }
        }

        if (tool.SecretReferences is null)
        {
            errors.Add(new($"{prefix}SecretReferences", "Secret references cannot be null."));
        }
        else
        {
            foreach (var reference in tool.SecretReferences)
            {
                if (reference.Value is null || !SecretReference.IsMatch(reference.Value))
                {
                    errors.Add(new($"{prefix}SecretReferences[{reference.Key}]", "Use env:NAME or file:/path, never the secret."));
                }
            }
        }
    }

    public static List<ConfigurationError> Check(ToolExecution execution)
    {
        var errors = new List<ConfigurationError>();
        if (string.IsNullOrWhiteSpace(execution.ToolName))
        {
            errors.Add(new("ToolName", "Tool name is required."));
        }

        if (execution.Status == ExecutionStatus.Failed
            && string.IsNullOrWhiteSpace(execution.Output) && !(execution.Errors?.Count > 0))
        {
            errors.Add(new("Errors", "A failed execution needs a diagnostic."));
        }

        if (execution.Progress is < 0 or > 100)
        {
            errors.Add(new("Progress", "Progress is a percentage."));
        }

        if (execution.EndedAt < execution.StartedAt)
        {
            errors.Add(new("EndedAt", "Execution cannot end before it starts."));
        }

        return errors;
    }

    public static List<ConfigurationError> Check(ToolChain chain)
    {
        var errors = new List<ConfigurationError>();
        if (chain.Tools is null || chain.Tools.Count == 0 || chain.Dependencies is null || chain.ExecutionOrder is null)
        {
            errors.Add(new("Tools", "A tool chain needs tools, dependencies and an order."));
            return errors;
        }

        Tools(chain.Tools, "Tools", errors);

        foreach (var pair in chain.Dependencies)
        {
            if (!chain.Tools.ContainsKey(pair.Key)
                || pair.Value is null || pair.Value.Any(d => d is null || !chain.Tools.ContainsKey(d)))
            {
                errors.Add(new($"Dependencies[{pair.Key}]", "Dependencies must name configured tools."));
                return errors;
            }
        }

        // The given order (or, without one, any order at all) must place dependencies first.
        var done = new HashSet<string>();
        if (chain.ExecutionOrder.Count > 0)
        {
            foreach (var name in chain.ExecutionOrder)
            {
                if (name is null || !chain.Tools.ContainsKey(name) || !Ready(name) || !done.Add(name))
                {
                    errors.Add(new("ExecutionOrder", "Order must list configured tools once, after their dependencies."));
                    break;
                }
            }
        }
        else
        {
            while (chain.Tools.Keys.FirstOrDefault(n => !done.Contains(n) && Ready(n)) is { } next)
            {
                done.Add(next);
            }

            if (done.Count < chain.Tools.Count)
            {
                errors.Add(new("Dependencies", "Dependencies are circular."));
            }
        }

        return errors;

        bool Ready(string name) => !chain.Dependencies.TryGetValue(name, out var needs) || needs.All(done.Contains);
    }

    private static void Annotations(object instance, string path, List<ConfigurationError> errors)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        errors.AddRange(results.Select(r => new ConfigurationError($"{path}.{r.MemberNames.First()}", r.ErrorMessage!)));
    }
}
