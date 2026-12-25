using CyberAus.Trex;

namespace CyberAus.Trex.Assessment;

public sealed record RevalidationResult(
    IReadOnlyList<string> StillPresent,
    IReadOnlyList<ReconciledComponent> NewComponents,
    IReadOnlyList<string> VanishedComponents,
    IReadOnlyList<string> MissingEvidence,
    AssessmentPlan RevalidatedPlan);

/// <summary>
/// Rebuilds the inventory from saved settings and compares it to the previous plan. New
/// observations are reported, never silently adopted; vanished components become missing
/// evidence rather than passes.
/// </summary>
public static class InventoryRevalidator
{
    public static RevalidationResult Revalidate(
        Configuration configuration, AssessmentPlan previousPlan,
        IReadOnlyList<IInventorySource> sources, IReadOnlySet<string> approvedKeys, string baselineJson)
    {
        ArgumentNullException.ThrowIfNull(previousPlan);
        var current = InventoryReconciler.Reconcile(sources, configuration, approvedKeys);
        var previousKeys = previousPlan.Selections.Select(s => s.IdentityKey).ToHashSet(StringComparer.Ordinal);
        var currentKeys = current.Components.Select(c => c.IdentityKey).ToHashSet(StringComparer.Ordinal);

        var stillPresent = previousPlan.Selections.Select(s => s.IdentityKey).Where(currentKeys.Contains).ToArray();
        var vanished = previousPlan.Selections.Select(s => s.IdentityKey).Where(k => !currentKeys.Contains(k)).ToArray();
        var newComponents = current.Components.Where(c => !previousKeys.Contains(c.IdentityKey))
            .Concat(current.Suggestions.Where(s => !previousKeys.Contains(s.IdentityKey))
                .Select(s => new ReconciledComponent(s.IdentityKey, s.Kind, s.Name, s.Address, s.Port, s.Service,
                    new[] { s.SourceName }, s.Confidence, false)))
            .ToArray();

        var retained = new ReconciledInventory(
            current.Components.Where(c => previousKeys.Contains(c.IdentityKey)).ToArray(),
            current.Suggestions, current.Conflicts, current.Excluded);
        return new RevalidationResult(
            stillPresent, newComponents, vanished,
            vanished.Select(k => $"No current evidence for previously planned component {k}.").ToArray(),
            PlanSelector.Select(retained, baselineJson));
    }
}
