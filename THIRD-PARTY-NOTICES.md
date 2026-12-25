# Third-party components

Each keeps its own licence. Review this list when dependencies change.

| Component | Use | Licence |
| --- | --- | --- |
| MITRE hdf-libs 3.9.0 schemas and example documents | Vendored generator inputs and test fixtures | Apache-2.0 (`src/CyberAus.Trex/Hdf/Schemas/LICENSE.md`) |
| Corvus.Text.Json, Corvus.Regex.Ecma262, code generator | Schema validation | Apache-2.0 |
| NodaTime | Dependency of Corvus | Apache-2.0 |
| quicktype-core | Model generation only, not shipped | Apache-2.0 |
| Microsoft .NET libraries | Runtime | MIT |
| CommandLineParser, Spectre.Console | CLI | MIT |
| xUnit | Tests only | Apache-2.0 |
| Shouldly, NSubstitute | Tests only | BSD-3-Clause |

## Bundled in the Docker image (201)

Each is pinned and checksum-verified at build time (see `Dockerfile`). The SAF package also
carries its own licence and readme under `/usr/lib/@mitre/saf/`.

| Component | Version | Use | Licence |
| --- | --- | --- | --- |
| MITRE hdf-libs (hdf CLI, built from source) | 3.9.0 | HDF validation and conversion | Apache-2.0 |
| MITRE SAF CLI | 1.8.0 | SAF conversion and comparison | Apache-2.0 |
| Trivy | 0.77.0 | Vulnerability scanning | Apache-2.0 |
| Syft | 1.58.0 | SBOM inventory | Apache-2.0 |
| OSV-Scanner | 2.8.1 | Lockfile vulnerability scanning | Apache-2.0 |
| Gitleaks | 8.30.1 | Secret detection | MIT |
| Naabu | 2.8.0 | Port discovery on controlled targets | MIT |
| Conftest | 0.71.1 | Policy testing | Apache-2.0 |
| Goss | 0.4.10 | System validation | Apache-2.0 |
