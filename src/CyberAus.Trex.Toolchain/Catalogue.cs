namespace CyberAus.Trex.Toolchain;

/// <summary>
/// The 201 candidate catalogue, with the disposition recorded in the 201 handoff. Versions are the
/// pins used by the Dockerfile; readiness compares a live probe against the pin.
/// </summary>
public static class ToolCatalogue
{
    private static ToolCatalogueEntry Bundled(string name, string area, string executable, string expectedVersion,
        string documentation, string licence, string[]? settings = null, string[]? versionArguments = null) =>
        new(name, area, ToolRole.Bundled, executable, versionArguments ?? ["--version"], expectedVersion,
            settings ?? Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
            documentation, licence, "Bundled in the image");

    private static ToolCatalogueEntry NotBundled(string name, string area, ToolRole role, string documentation,
        string licence, string disposition, string[]? settings = null, string[]? secrets = null) =>
        new(name, area, role, null, null, null,
            settings ?? Array.Empty<string>(), secrets ?? Array.Empty<string>(), Array.Empty<string>(),
            documentation, licence, disposition);

    public static IReadOnlyList<ToolCatalogueEntry> All { get; } = new[]
    {
        Bundled("hdf", "HDF and interoperability", "hdf", "3.9.0",
            "https://github.com/mitre/hdf-libs", "Apache-2.0"),
        Bundled("saf", "HDF and interoperability", "saf", "1.8.0",
            "https://github.com/mitre/saf", "Apache-2.0"),
        NotBundled("heimdall-lite", "HDF and interoperability", ToolRole.External,
            "https://github.com/mitre/heimdall", "Apache-2.0",
            "External consumer: generated HDF is opened in Heimdall Lite, which is not bundled"),
        Bundled("naabu", "Inventory", "naabu", "2.8.0",
            "https://github.com/projectdiscovery/naabu", "MIT", versionArguments: ["-version"]),
        NotBundled("nmap", "Inventory", ToolRole.ImportOnly,
            "https://nmap.org", "BSD",
            "Import-only: operator-supplied Nmap XML reports; Nmap is not bundled"),
        Bundled("trivy", "Software and containers", "trivy", "0.77.0",
            "https://github.com/aquasecurity/trivy", "Apache-2.0"),
        Bundled("syft", "Software and containers", "syft", "1.58.0",
            "https://github.com/anchore/syft", "Apache-2.0"),
        Bundled("osv-scanner", "Software and containers", "osv-scanner", "2.8.1",
            "https://github.com/google/osv-scanner", "Apache-2.0"),
        Bundled("gitleaks", "Software and containers", "gitleaks", "8.30.1",
            "https://github.com/gitleaks/gitleaks", "MIT"),
        NotBundled("opengrep", "Software and containers", ToolRole.Deferred,
            "https://github.com/opengrep/opengrep", "LGPL-2.1",
            "Deferred: scanning-engine overlap; needs a pinned ruleset decision"),
        NotBundled("cosign", "Supply-chain evidence", ToolRole.External,
            "https://github.com/sigstore/cosign", "Apache-2.0",
            "External: signing and verification trust infrastructure supplied by the operator"),
        NotBundled("slsa-verifier", "Supply-chain evidence", ToolRole.External,
            "https://github.com/slsa-framework/slsa-verifier", "Apache-2.0",
            "External: provider and attestation trust infrastructure supplied by the operator"),
        NotBundled("sbom-utility", "Supply-chain evidence", ToolRole.Deferred,
            "https://github.com/CycloneDX/sbom-utility", "Apache-2.0",
            "Deferred: overlaps Syft SBOM generation; no separate acceptance path yet"),
        Bundled("conftest", "Configuration", "conftest", "0.71.1",
            "https://github.com/open-policy-agent/conftest", "Apache-2.0", settings: ["policyPath"]),
        Bundled("goss", "Configuration", "goss", "0.4.10",
            "https://github.com/goss-org/goss", "Apache-2.0", settings: ["gossFile"]),
        NotBundled("checkov", "Configuration", ToolRole.ImportOnly,
            "https://github.com/bridgecrewio/checkov", "Apache-2.0",
            "Import-only: operator-supplied Checkov JSON reports; Python distribution is not bundled"),
        NotBundled("zap", "Web, transport and email", ToolRole.Deferred,
            "https://www.zaproxy.org", "Apache-2.0",
            "Deferred: heavy Java runtime; needs a controlled target environment (202)"),
        NotBundled("testssl.sh", "Web, transport and email", ToolRole.External,
            "https://testssl.sh", "GPL-2.0",
            "External: run against an operator-supplied TLS endpoint"),
        NotBundled("checkdmarc", "Web, transport and email", ToolRole.External,
            "https://github.com/dmarcolab/checkdmarc", "MIT",
            "External: DNS checks against operator-supplied domains"),
        NotBundled("prowler", "Cloud and identity", ToolRole.External,
            "https://github.com/prowler-cloud/prowler", "Apache-2.0",
            "External: cloud-provider credentials supplied by the operator", secrets: ["credentials"]),
        NotBundled("azure-quick-review", "Cloud and identity", ToolRole.External,
            "https://github.com/Azure/azure-quick-review", "MIT",
            "External: Azure credentials supplied by the operator", secrets: ["credentials"]),
        NotBundled("go-ftw", "OpenWAF and Goat", ToolRole.Deferred,
            "https://github.com/Kong/go-ftw", "Apache-2.0",
            "Deferred: controlled Goat test environment belongs to 202"),
        NotBundled("playwright-chromium", "OpenWAF and Goat", ToolRole.Deferred,
            "https://playwright.dev", "Apache-2.0",
            "Deferred: browser test environment belongs to 202/204"),
    };
}
