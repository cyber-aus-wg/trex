using CyberAus.Trex;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R01: a fresh run consumes saved settings, revalidates scope, and reports missing
/// evidence without silently expanding the reviewed boundary.</summary>
public sealed class RevalidationTests
{
    private static Configuration BaseConfiguration() => new()
    {
        Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org", Website = "example.org" },
        Infrastructure = new Infrastructure { Scope = "www.example.org", Exclusions = ["staging.example.org"] },
    };

    private static string Baseline => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "assessment", "baseline.json"));

    private static AssessmentPlan PreviousPlan() => PlanSelector.Select(
        InventoryReconciler.Reconcile([new FullSource()], BaseConfiguration(), new HashSet<string>()),
        Baseline);

    [Fact]
    public void VanishedComponentIsReportedAsMissingEvidence()
    {
        var result = InventoryRevalidator.Revalidate(BaseConfiguration(), PreviousPlan(), [new PartialSource()], new HashSet<string>(), Baseline);

        result.VanishedComponents.ShouldContain("db.example.org:5432");
        result.StillPresent.ShouldContain("web.example.org:443");
        result.MissingEvidence.ShouldNotBeEmpty();
    }

    [Fact]
    public void NewUnapprovedObservationDoesNotExpandThePlan()
    {
        var result = InventoryRevalidator.Revalidate(BaseConfiguration(), PreviousPlan(), [new PartialSource()], new HashSet<string>(), Baseline);

        result.NewComponents.Select(c => c.IdentityKey).ShouldContain("aws-account-999999999999");
        result.NewComponents.ShouldNotContain(c => result.StillPresent.Contains(c.IdentityKey));
        // The revalidated plan keeps only previously approved, still-present components.
        result.RevalidatedPlan.Selections.Select(s => s.IdentityKey).ShouldNotContain("aws-account-999999999999");
    }

    private sealed class FullSource : IInventorySource
    {
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration) => new[]
        {
            new InventoryObservation("imported-nmap", "web.example.org:443", "service", "Website", "203.0.113.10", 443, "https", null, ObservationConfidence.Observed, true),
            new InventoryObservation("imported-nmap", "db.example.org:5432", "database", "Database", "203.0.113.30", 5432, "postgres", null, ObservationConfidence.Observed, true),
        };
    }

    private sealed class PartialSource : IInventorySource
    {
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration) => new[]
        {
            new InventoryObservation("imported-nmap", "web.example.org:443", "service", "Website", "203.0.113.10", 443, "https", null, ObservationConfidence.Observed, true),
            new InventoryObservation("provider-discovery", "aws-account-999999999999", "account", "AWS account 999999999999", null, null, null, null, ObservationConfidence.Observed, false),
        };
    }
}
