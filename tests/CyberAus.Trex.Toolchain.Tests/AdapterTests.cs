using System.Text.Json;
using CyberAus.Trex.Hdf;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Toolchain.Tests;

/// <summary>201-R02 · T05/T06: per-format conversion of sanitised native samples to validated
/// HDF Results, with attribution and no invented passes on failure.</summary>
public sealed class AdapterTests
{
    private static string Fixture(params string[] parts) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "tools", Path.Combine(parts)));

    private static IToolAdapter Adapter(string toolName) => toolName switch
    {
        "trivy" => new TrivyAdapter(),
        "osv-scanner" => new OsvScannerAdapter(),
        "syft" => new SyftAdapter(),
        "gitleaks" => new GitleaksAdapter(),
        "naabu" => new NaabuAdapter(),
        "conftest" => new ConftestAdapter(),
        "goss" => new GossAdapter(),
        "nmap" => new NmapXmlAdapter(),
        "checkov" => new CheckovAdapter(),
        _ => throw new ArgumentOutOfRangeException(nameof(toolName)),
    };

    private static JsonElement Root(ConversionResult result)
    {
        result.Succeeded.ShouldBeTrue(string.Join("; ", result.Errors));
        return JsonDocument.Parse(result.HdfJson!).RootElement;
    }

    private static JsonElement[] Requirements(JsonElement doc) =>
        doc.GetProperty("baselines")[0].GetProperty("requirements").EnumerateArray().ToArray();

    [Theory]
    [InlineData("trivy", "conversion", "trivy.json")]
    [InlineData("syft", "conversion", "syft.json")]
    [InlineData("osv-scanner", "conversion", "osv-scanner.json")]
    [InlineData("gitleaks", "conversion", "gitleaks.json")]
    [InlineData("naabu", "conversion", "naabu.jsonl")]
    [InlineData("conftest", "conversion", "conftest.json")]
    [InlineData("goss", "conversion", "goss.json")]
    [InlineData("nmap", "import", "nmap.xml")]
    [InlineData("checkov", "import", "checkov.json")]
    public void NativeSampleConvertsToValidAttributedHdf(string tool, string folder, string file)
    {
        var result = Adapter(tool).Convert(Fixture(folder, file), "run-test-1");
        var root = Root(result);
        HdfValidator.Validate(HdfDocumentType.Results, result.HdfJson!).IsValid.ShouldBeTrue();
        Guid.TryParse(root.GetProperty("id").GetString(), out _).ShouldBeTrue("id must be a UUID");
        root.GetProperty("tool").GetProperty("name").GetString().ShouldBe(tool);
        root.GetProperty("generator").GetProperty("name").GetString().ShouldContain(tool);
        Requirements(root).ShouldNotBeEmpty();
    }

    [Fact]
    public void TrivyVulnerabilityBecomesFailingRequirementWithPackageIdentity()
    {
        var root = Root(Adapter("trivy").Convert(Fixture("conversion", "trivy.json"), "run-1"));
        var failing = Requirements(root).Where(r => r.GetProperty("results")[0].GetProperty("status").GetString() == "failed").ToArray();
        failing.Length.ShouldBe(1);
        failing[0].GetProperty("id").GetString().ShouldContain("CVE-2024-12345");
        failing[0].GetProperty("descriptions")[0].GetProperty("data").GetString().ShouldContain("openssl");
    }

    [Fact]
    public void GitleaksFindingNeverCarriesTheSecretIntoHdf()
    {
        var result = Adapter("gitleaks").Convert(Fixture("conversion", "gitleaks.json"), "run-1");
        result.Succeeded.ShouldBeTrue();
        result.HdfJson.ShouldNotContain("AKIAIOSFODNN7EXAMPLE");
        result.HdfJson.ShouldContain("generic-api-key");
    }

    [Fact]
    public void NmapImportKeepsOnlyOpenPortsAsFindings()
    {
        var root = Root(Adapter("nmap").Convert(Fixture("import", "nmap.xml"), "run-1"));
        var ids = Requirements(root).Select(r => r.GetProperty("id").GetString()).ToArray();
        ids.ShouldContain("127.0.0.1:22/tcp");
        ids.ShouldContain("127.0.0.1:443/tcp");
        ids.ShouldNotContain("127.0.0.1:80/tcp");
    }

    [Fact]
    public void EmptyNaabuOutputIsAValidPassNotAnError()
    {
        var root = Root(Adapter("naabu").Convert(Fixture("conversion", "naabu-empty.jsonl"), "run-1"));
        Requirements(root).Single().GetProperty("results")[0].GetProperty("status").GetString().ShouldBe("passed");
    }

    [Fact]
    public void UnsupportedTrivySchemaVersionFailsWithoutHdf()
    {
        var result = Adapter("trivy").Convert(Fixture("conversion", "trivy-unsupported.json"), "run-1");
        result.Succeeded.ShouldBeFalse();
        result.HdfJson.ShouldBeNull();
        result.Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public void MalformedNativeInputFailsWithoutHdf()
    {
        Adapter("trivy").Convert(Fixture("conversion", "trivy-invalid.json"), "run-1").Succeeded.ShouldBeFalse();
        Adapter("nmap").Convert(Fixture("import", "nmap-invalid.xml"), "run-1").Succeeded.ShouldBeFalse();
    }
}
