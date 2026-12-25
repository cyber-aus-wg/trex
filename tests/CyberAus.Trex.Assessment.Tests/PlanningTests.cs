using CyberAus.Trex;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R01: reconciled inventory becomes a validated HDF System; the plan maps
/// requirements only to applicable, in-scope components.</summary>
public sealed class PlanningTests
{
    private static Configuration BaseConfiguration() => new()
    {
        Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org", Website = "example.org" },
        Infrastructure = new Infrastructure { Scope = "www.example.org", Exclusions = ["staging.example.org"] },
    };

    private static string Baseline => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "assessment", "baseline.json"));

    [Fact]
    public void SystemDocumentValidatesAgainstTheHdfSchema()
    {
        var inventory = InventoryReconciler.Reconcile([new ConfigurationInventorySource()], BaseConfiguration(), new HashSet<string>());
        var validation = HdfSystemBuilder.Build(inventory, BaseConfiguration(), out var json);
        validation.IsValid.ShouldBeTrue(string.Join("; ", validation.Errors.Select(e => e.ToString())));
        json.ShouldContain("Example Org");
    }

    [Fact]
    public void PlanMapsRequirementsOnlyToApplicableComponents()
    {
        var inventory = InventoryReconciler.Reconcile(
            [new FixtureSource()], BaseConfiguration(), new HashSet<string>());
        var plan = PlanSelector.Select(inventory, Baseline);

        var host = plan.Selections.Single(s => s.IdentityKey == "web.example.org:443");
        host.ComponentType.ShouldBe("host");
        host.RequirementIds.ShouldBe(new[] { "REQ-HOST-1", "REQ-ALL-1" });

        var database = plan.Selections.Single(s => s.IdentityKey == "db.example.org:5432");
        database.ComponentType.ShouldBe("database");
        database.RequirementIds.ShouldBe(new[] { "REQ-DB-1", "REQ-ALL-1" });
    }

    [Fact]
    public void PlanDocumentValidatesAgainstTheHdfSchema()
    {
        var inventory = InventoryReconciler.Reconcile([new ConfigurationInventorySource()], BaseConfiguration(), new HashSet<string>());
        var plan = PlanSelector.Select(inventory, Baseline);
        var validation = PlanSelector.Build(plan, "#baseline-fixture", out var json);
        validation.IsValid.ShouldBeTrue(string.Join("; ", validation.Errors.Select(e => e.ToString())));
        json.ShouldContain("#baseline-fixture");
    }

    private sealed class FixtureSource : IInventorySource
    {
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration) => new[]
        {
            new InventoryObservation("imported-nmap", "web.example.org:443", "service", "Website", "203.0.113.10", 443, "https", null, ObservationConfidence.Observed, true),
            new InventoryObservation("imported-nmap", "db.example.org:5432", "database", "Database", "203.0.113.30", 5432, "postgres", null, ObservationConfidence.Observed, true),
        };
    }
}
