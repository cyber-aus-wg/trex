using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R02 · T09: each selected area produces a traceable outcome from controlled
/// evidence, or an explicit limitation when evidence is missing or permissions are limited.
/// Missing evidence never counts as a pass.</summary>
public sealed class EvaluatorTests
{
    private static string Evidence(params string[] parts) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "assessment", Path.Combine(parts)));

    private static ReconciledComponent Web() => new(
        "web.example.org:443", "service", "Website", "203.0.113.10", 443, "https",
        new[] { "imported-nmap" }, ObservationConfidence.Observed, false);

    private static ReconciledComponent Database() => new(
        "db.example.org:5432", "database", "Database", "203.0.113.30", 5432, "postgres",
        new[] { "imported-nmap" }, ObservationConfidence.Observed, false);

    [Fact]
    public void InfrastructureReportsOpenPortsFromEvidence()
    {
        var outcome = new InfrastructureEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["naabu"] = Evidence("infrastructure", "naabu-web.jsonl") });

        outcome.Status.ShouldBe(AreaStatus.Failed);
        outcome.Detail.ShouldContain("8080");
    }

    [Fact]
    public void InfrastructureWithoutEvidenceIsALimitationNotAPass()
    {
        var outcome = new InfrastructureEvaluator().Evaluate(Web(), new Dictionary<string, string>());
        outcome.Status.ShouldBe(AreaStatus.Limitation);
    }

    [Fact]
    public void WebEvidenceChecksTlsAndSecurityHeaders()
    {
        var outcome = new WebEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["http-observation"] = Evidence("infrastructure", "web-observation.json") });
        outcome.Status.ShouldBe(AreaStatus.Passed);

        var plain = new WebEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["http-observation"] = Evidence("infrastructure", "web-observation-plain-http.json") });
        plain.Status.ShouldBe(AreaStatus.Failed);
        plain.Detail.ShouldContain("https");
    }

    [Fact]
    public void EmailEvidenceChecksDmarcPosture()
    {
        var outcome = new EmailEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["checkdmarc"] = Evidence("infrastructure", "email-dmarc.json") });
        outcome.Status.ShouldBe(AreaStatus.Passed);
    }

    [Fact]
    public void LimitedProviderPermissionsAreALimitation()
    {
        var outcome = new CloudEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["provider"] = Evidence("providers", "cloud-account-limited.json") });
        outcome.Status.ShouldBe(AreaStatus.Limitation);
        outcome.Detail.ShouldContain("s3:ListAllMyBuckets");
    }

    [Fact]
    public void FullProviderPermissionsSurfaceFindings()
    {
        var outcome = new CloudEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["provider"] = Evidence("providers", "cloud-account-full.json") });
        outcome.Status.ShouldBe(AreaStatus.Failed);
        outcome.Detail.ShouldContain("FINDING-1");
    }

    [Fact]
    public void IdentityDirectoryEvidencePassesWhenClean()
    {
        var outcome = new IdentityEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["provider"] = Evidence("providers", "identity-directory.json") });
        outcome.Status.ShouldBe(AreaStatus.Passed);
    }

    [Fact]
    public void SoftwareEvidenceSurfacesVulnerabilities()
    {
        var outcome = new SoftwareEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["trivy"] = Evidence("software", "trivy-app.json") });
        outcome.Status.ShouldBe(AreaStatus.Failed);
        outcome.Detail.ShouldContain("CVE-2024-12345");
    }

    [Fact]
    public void SoftwareWithoutEvidenceIsALimitation()
    {
        new SoftwareEvaluator().Evaluate(Web(), new Dictionary<string, string>()).Status.ShouldBe(AreaStatus.Limitation);
    }

    [Fact]
    public void ContainersEvidenceReportsInventoryAndMissingScan()
    {
        var outcome = new ContainersEvaluator().Evaluate(Web(),
            new Dictionary<string, string> { ["syft"] = Evidence("software", "image-syft.json") });
        outcome.Status.ShouldBe(AreaStatus.Limitation, "an inventory alone does not prove a scan");
        outcome.Detail.ShouldContain("nginx");
    }

    [Fact]
    public void ResilienceReportsBackupEvidenceAndMissingBackupAsLimitation()
    {
        var present = new ResilienceEvaluator().Evaluate(Database(),
            new Dictionary<string, string> { ["backup"] = Evidence("providers", "backup-present.json") });
        present.Status.ShouldBe(AreaStatus.Passed);

        var missing = new ResilienceEvaluator().Evaluate(Database(), new Dictionary<string, string>());
        missing.Status.ShouldBe(AreaStatus.Limitation);
    }
}
