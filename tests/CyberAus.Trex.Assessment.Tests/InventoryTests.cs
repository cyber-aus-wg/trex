using System.Text.Json;
using CyberAus.Trex;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R01 · T08: reconcile approved inputs into one component per resource, keep
/// provenance and conflicts, respect exclusions, and never promote suggestions.</summary>
public sealed class InventoryTests
{
    private static IInventorySource Load(string file)
    {
        var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "assessment", "inventory", file)));
        return new FixtureInventorySource(document.RootElement.GetProperty("sources"));
    }

    private static Configuration BaseConfiguration() => new()
    {
        Organisation = new Organisation { Name = "Example Org", BusinessEmail = "admin@example.org", Website = "example.org" },
        Infrastructure = new Infrastructure { Scope = "www.example.org", Exclusions = ["staging.example.org"] },
    };

    [Fact]
    public void DuplicateObservationsProduceOneComponentWithProvenance()
    {
        var inventory = InventoryReconciler.Reconcile([Load("two-sources.json")], BaseConfiguration(), new HashSet<string>());

        var web = inventory.Components.Single(c => c.IdentityKey == "web.example.org:443");
        web.Sources.ShouldBe(new[] { "configuration", "imported-nmap" });
        web.Confidence.ShouldBe(ObservationConfidence.Observed);
        inventory.Components.Count(c => c.IdentityKey == "web.example.org:443").ShouldBe(1);
    }

    [Fact]
    public void ExclusionsApplyToEverySource()
    {
        var inventory = InventoryReconciler.Reconcile([Load("two-sources.json")], BaseConfiguration(), new HashSet<string>());

        inventory.Components.Select(c => c.IdentityKey).ShouldNotContain("staging.example.org:443");
        inventory.Excluded.Select(e => e.IdentityKey).ShouldContain("staging.example.org:443");
    }

    [Fact]
    public void ConflictingObservationsArePreservedNotAveraged()
    {
        var inventory = InventoryReconciler.Reconcile([Load("conflict.json")], BaseConfiguration(), new HashSet<string>());

        var component = inventory.Components.Single(c => c.IdentityKey == "web.example.org:443");
        component.HasConflicts.ShouldBeTrue();
        var conflict = inventory.Conflicts.Single(c => c.IdentityKey == "web.example.org:443");
        conflict.Field.ShouldBe("address");
        conflict.Values.ShouldBe(new[] { "203.0.113.10", "203.0.113.99" });
    }

    [Fact]
    public void UnapprovedObservationsStaySuggestions()
    {
        var inventory = InventoryReconciler.Reconcile([Load("suggestions.json")], BaseConfiguration(), new HashSet<string>());

        inventory.Components.Select(c => c.IdentityKey).ShouldContain("aws-account-210987654321");
        inventory.Components.Select(c => c.IdentityKey).ShouldNotContain("aws-account-123456789012");
        inventory.Suggestions.Select(s => s.IdentityKey).ShouldContain("aws-account-123456789012");
        inventory.Suggestions.Select(s => s.IdentityKey).ShouldContain("example.org");
        var inferred = inventory.Suggestions.Single(s => s.IdentityKey == "example.org");
        inferred.Confidence.ShouldBe(ObservationConfidence.Inferred);
    }

    [Fact]
    public void OrganisationWithoutWebsiteProducesNoWebObservation()
    {
        var configuration = BaseConfiguration();
        configuration.Organisation.Website = null;
        var inventory = InventoryReconciler.Reconcile([new ConfigurationInventorySource()], configuration, new HashSet<string>());

        inventory.Components.ShouldBeEmpty();
        inventory.Suggestions.ShouldBeEmpty();
    }

    [Fact]
    public void InvalidScopeIsRejectedBeforeSourcesAreConsulted()
    {
        var configuration = BaseConfiguration();
        configuration.Infrastructure.Scope = string.Empty;
        var counting = new CountingInventorySource();

        Should.Throw<ArgumentException>(() => InventoryReconciler.Reconcile([counting], configuration, new HashSet<string>()));
        counting.Calls.ShouldBe(0);
    }

    private sealed class CountingInventorySource : IInventorySource
    {
        public int Calls { get; private set; }
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration)
        {
            Calls++;
            return Array.Empty<InventoryObservation>();
        }
    }

    private sealed class FixtureInventorySource(JsonElement sources) : IInventorySource
    {
        public IReadOnlyList<InventoryObservation> Observe(Configuration configuration) =>
            sources.EnumerateArray().SelectMany(source =>
                source.GetProperty("observations").EnumerateArray().Select(o => new InventoryObservation(
                    source.GetProperty("name").GetString()!,
                    o.GetProperty("identityKey").GetString()!,
                    o.GetProperty("kind").GetString()!,
                    o.GetProperty("name").GetString()!,
                    o.TryGetProperty("address", out var a) ? a.GetString() : null,
                    o.TryGetProperty("port", out var p) && p.TryGetInt32(out var n) ? n : null,
                    o.TryGetProperty("service", out var s) ? s.GetString() : null,
                    o.TryGetProperty("version", out var v) ? v.GetString() : null,
                    o.GetProperty("confidence").GetString() == "inferred" ? ObservationConfidence.Inferred : ObservationConfidence.Observed,
                    o.GetProperty("approved").GetBoolean()))
            ).ToArray();
    }
}
