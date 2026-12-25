using CyberAus.Trex;

namespace CyberAus.Trex.Assessment;

public enum ObservationConfidence { Observed, Inferred }

/// <summary>One source's view of a resource. Approved observations may enter the plan;
/// unapproved ones remain suggestions.</summary>
public sealed record InventoryObservation(
    string SourceName, string IdentityKey, string Kind, string Name,
    string? Address, int? Port, string? Service, string? Version,
    ObservationConfidence Confidence, bool Approved);

public interface IInventorySource
{
    IReadOnlyList<InventoryObservation> Observe(Configuration configuration);
}

public sealed record ReconciledComponent(
    string IdentityKey, string Kind, string Name, string? Address, int? Port, string? Service,
    IReadOnlyList<string> Sources, ObservationConfidence Confidence, bool HasConflicts);

public sealed record InventoryConflict(string IdentityKey, string Field, IReadOnlyList<string> Values);

public sealed record ReconciledInventory(
    IReadOnlyList<ReconciledComponent> Components,
    IReadOnlyList<InventoryObservation> Suggestions,
    IReadOnlyList<InventoryConflict> Conflicts,
    IReadOnlyList<InventoryObservation> Excluded);

/// <summary>
/// Merges approved observations into one component per identity key, preserving provenance and
/// conflicts. Exclusions apply to every source; unapproved observations stay suggestions.
/// </summary>
public static class InventoryReconciler
{
    public static ReconciledInventory Reconcile(
        IReadOnlyList<IInventorySource> sources, Configuration configuration, IReadOnlySet<string> approvedKeys)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(approvedKeys);
        if (string.IsNullOrWhiteSpace(configuration.Infrastructure?.Scope))
        {
            throw new ArgumentException("An assessment needs a reviewed scope before inventory is gathered.", nameof(configuration));
        }

        var excluded = new List<InventoryObservation>();
        var suggestions = new List<InventoryObservation>();
        var approved = new List<InventoryObservation>();
        foreach (var source in sources)
        {
            foreach (var observation in source.Observe(configuration))
            {
                if (IsExcluded(observation.IdentityKey, configuration.Infrastructure.Exclusions))
                {
                    excluded.Add(observation);
                }
                else if (observation.Approved || approvedKeys.Contains(observation.IdentityKey))
                {
                    approved.Add(observation);
                }
                else
                {
                    suggestions.Add(observation);
                }
            }
        }

        var components = new List<ReconciledComponent>();
        var conflicts = new List<InventoryConflict>();
        foreach (var group in approved.GroupBy(o => o.IdentityKey, StringComparer.Ordinal))
        {
            var first = group.First();
            var componentConflicts = new List<InventoryConflict>();
            foreach (var (field, values) in new[]
                     {
                         ("name", group.Select(o => o.Name).Where(v => v is not null)),
                         ("address", group.Select(o => o.Address).Where(v => v is not null)),
                         ("port", group.Select(o => o.Port?.ToString()).Where(v => v is not null)),
                         ("service", group.Select(o => o.Service).Where(v => v is not null)),
                     })
            {
                var distinct = values!.Distinct(StringComparer.Ordinal).ToArray();
                if (distinct.Length > 1)
                {
                    componentConflicts.Add(new InventoryConflict(first.IdentityKey, field, distinct));
                }
            }

            conflicts.AddRange(componentConflicts);
            components.Add(new ReconciledComponent(
                first.IdentityKey, first.Kind, first.Name, first.Address, first.Port, first.Service,
                group.Select(o => o.SourceName).Distinct(StringComparer.Ordinal).ToArray(),
                group.Any(o => o.Confidence == ObservationConfidence.Observed)
                    ? ObservationConfidence.Observed : ObservationConfidence.Inferred,
                componentConflicts.Count > 0));
        }

        return new ReconciledInventory(components, suggestions, conflicts, excluded);
    }

    private static bool IsExcluded(string identityKey, IReadOnlyList<string> exclusions)
    {
        var host = identityKey.Split(':')[0];
        return exclusions.Any(exclusion => !string.IsNullOrWhiteSpace(exclusion)
            && (string.Equals(identityKey, exclusion, StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, exclusion, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + exclusion, StringComparison.OrdinalIgnoreCase)));
    }
}

/// <summary>Observations derived from the operator's own saved configuration.</summary>
public sealed class ConfigurationInventorySource : IInventorySource
{
    public IReadOnlyList<InventoryObservation> Observe(Configuration configuration)
    {
        var observations = new List<InventoryObservation>();
        if (configuration.Organisation.WebsiteDomain is { } domain)
        {
            var secure = configuration.Organisation.Website?.Trim().ToLowerInvariant().StartsWith("http://", StringComparison.Ordinal) == false;
            observations.Add(new InventoryObservation(
                "configuration", $"{domain}:{(secure ? 443 : 80)}", "service", "Website",
                null, secure ? 443 : 80, secure ? "https" : "http",
                null, ObservationConfidence.Observed, true));
        }

        foreach (var service in configuration.Infrastructure.Services.Where(s => s.IsEnabled))
        {
            observations.Add(new InventoryObservation(
                "configuration", service.Id, "service", service.Name,
                null, null, null, null, ObservationConfidence.Observed, true));
        }

        return observations;
    }
}
