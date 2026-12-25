# Trex toolchain: packaged image, readiness and self-test

The toolchain is delivered as one Docker image. Check it before configuring an assessment:
readiness never needs provider accounts, and the self-test runs every selected tool or import
path against packaged fixtures.

## Prerequisites

- Docker for the image build (`scripts/test-packaged.sh`).
- To run the CLI from source: .NET SDK 10, plus the tools you want to exercise on the host
  (the image bundles all selected tools; see the catalogue table below).

## Build and run

```bash
docker build -t trex:201 .
docker run --rm trex:201 version
docker run --rm trex:201 toolchain verify            # needs a saved config (see below)
docker run --rm trex:201 toolchain self-test         # no saved config needed
```

The image is assembled from published output only: the SDK and Go stages stay out of the final
image, which runs on the .NET 10 Ubuntu runtime as a non-root user. Bundled tools are pinned
and checksum-verified at build time. The Trivy and OSV-Scanner vulnerability databases are
prefetched as the runtime user.

`scripts/test-packaged.sh` builds the image and exercises startup, readiness, image contents,
the health check and the packaged self-test.

## Readiness

`toolchain verify` reports one line per catalogue entry: status, version, message and the time
of the check. Statuses are deliberately distinct:

| Status | Meaning |
| --- | --- |
| Ready | Installed, version matches the pin, required settings present. |
| Misconfigured | Invalid settings, a required setting or secret reference is missing, or the version differs from the pin. |
| MissingDependency | The executable or a dependency is not installed. |
| Unknown | The version probe ran but produced no usable version. |
| Disabled | Switched off in the saved configuration. Not a failure. |
| Suggested | Import-only or externally supplied; not bundled. |
| Optional | Deferred for this release. |

Invalid configuration is reported before any tool is dispatched. Secrets are never printed:
configuration holds `env:NAME` / `file:/path` references only.

## Self-test

`toolchain self-test` checks readiness, then executes every selected bundled tool against a
packaged fixture input and converts a native sample to a schema-validated HDF document;
import-only entries convert a fixture report. It prints one evidence line per entry and exits
0 only when every selected entry is evidenced. A version check alone never counts, and a
failed conversion or cancellation never produces a successful result.

## Catalogue

| Entry | Role | Version | Licence | Evidence path |
| --- | --- | --- | --- | --- |
| hdf | Bundled | 3.9.0 | Apache-2.0 | Validates the packaged HDF fixture |
| saf | Bundled | 1.8.0 | Apache-2.0 | Converts a bridged Checkov fixture (see bridge note) |
| heimdall-lite | External consumer | 2.2.7 (2020) | Apache-2.0 | Exchange not yet demonstrated — see handoff-201 |
| naabu | Bundled | 2.8.0 | MIT | Scans 127.0.0.1, converts JSONL |
| nmap | Import-only | 7.98 | BSD | Converts operator-supplied XML |
| trivy | Bundled | 0.77.0 | Apache-2.0 | Scans fixture tree, converts JSON |
| syft | Bundled | 1.58.0 | Apache-2.0 | Inventories fixture tree, converts JSON |
| osv-scanner | Bundled | 2.8.1 | Apache-2.0 | Scans fixture lockfile offline, converts JSON |
| gitleaks | Bundled | 8.30.1 | MIT | Scans fixture secrets, converts JSON (secrets never enter HDF) |
| opengrep | Deferred | — | LGPL-2.1 | Needs a pinned ruleset decision |
| cosign | External | — | Apache-2.0 | Operator-supplied trust infrastructure |
| slsa-verifier | External | — | Apache-2.0 | Operator-supplied trust infrastructure |
| sbom-utility | Deferred | — | Apache-2.0 | Overlaps Syft |
| conftest | Bundled | 0.71.1 | Apache-2.0 | Tests fixture policy, converts JSON (needs `policyPath`) |
| goss | Bundled | 0.4.10 | Apache-2.0 | Validates fixture `goss.yaml`, converts JSON (needs `gossFile`) |
| checkov | Import-only | — | Apache-2.0 | Converts operator-supplied JSON |
| zap | Deferred | — | Apache-2.0 | Controlled target environment (202) |
| testssl.sh | External | — | GPL-2.0 | Operator-supplied TLS endpoint |
| checkdmarc | External | — | MIT | Operator-supplied domains |
| prowler | External | — | Apache-2.0 | Operator-supplied cloud credentials |
| azure-quick-review | External | — | MIT | Operator-supplied Azure credentials |
| go-ftw | Deferred | — | Apache-2.0 | Controlled Goat environment (202) |
| playwright-chromium | Deferred | — | Apache-2.0 | Browser environment (202/204) |

### SAF version bridge

SAF 1.8.0's `checkov2hdf` converter assumes every `results` array is present and emits the
legacy `profiles/controls` HDF shape, not HDF 3.9.0 `baselines/requirements`. The self-test
supplies the missing empty arrays before conversion and checks that the expected check ids
survive. Trex's own Checkov adapter is the HDF 3.9.0 conversion path. SAF conversions of
HDF 3.9.0 documents (`hdf2csv`, `hdf2asff`) fail on SAF 1.8.0 for the same shape reason;
that path is recorded as incompatible in `handoff-201.md`, not as a pass.

## Errors and exit codes

As for the foundation CLI (see `docs/foundation.md`): 0 success, 1 failure (including a
failed self-test), 2 usage, 3 unavailable, 4 denied, 130 cancelled. Diagnostics name the
field, never its value.

## Verify

```bash
dotnet test Trex.slnx
scripts/test-packaged.sh trex:201
```
