# 201-toolchain · Handoff

## Scope and owner

- **Feature**: 201-toolchain · **Owner**: Maryanne Lynch · **Started**: 2026-12-25
- **Source revision**: `4626265` (200-foundation verified at `dc8da9a`, see `../200-foundation/handoff-200.md`) · **Candidate**: `trex:201` `sha256:c821194a…` (see T016–T019 evidence)
- **Entry evidence reconciled**: `dotnet test Trex.slnx` — 105 passed, 0 failed, 0 skipped (82 Trex.Tests, 23 Trex.Cli.Tests).

## Settled decisions

- **Naming (operator instruction, 2026-12-25)**: every application/project uses a `CyberAus` namespace prefix. The plan's `src/Trex.Toolchain/` and `tests/Trex.Toolchain.Tests/` become `src/CyberAus.Trex.Toolchain/` (namespace `CyberAus.Trex.Toolchain`) and `tests/CyberAus.Trex.Toolchain.Tests/` (namespace `CyberAus.Trex.Toolchain.Tests`). This follows the 200 precedent of keeping `CyberAus.Trex` names. Deviation recorded here per plan instruction.
- **Catalogue shape**: data-driven entries in the toolchain project (role, executable, version probe, expected version, required settings/secret references, dependencies, documentation URL, licence, disposition). Readiness is computed, never stored in configuration.
- **Conversion**: adapters emit HDF Results JSON and every output is checked with the 200 `HdfValidator` before it counts as converted. The native original is always retained in the evidence store first.
- **Candidate catalogue (T003, provisional until version evidence lands below)**: every candidate from `spec.md` is accounted for; none is silently dropped.

| Candidate | Area | Disposition (provisional) | Rationale / evidence needed |
| --- | --- | --- | --- |
| MITRE HDF CLI (`hdf`) | HDF and interoperability | Bundled | Validation/conversion reuse (C04); version and licence from release. |
| MITRE SAF CLI (`saf`) | HDF and interoperability | Bundled | SAF conversion/comparison (C04); version and licence from release. |
| Heimdall Lite | HDF and interoperability | External consumer | Desktop/Electron viewer; not a redistributable image component. Exchange = generated HDF opened by the consumer (T018). |
| Naabu | Inventory | Bundled | Benign port discovery on controlled local target; no Nmap service-probe database. |
| Nmap XML reports | Inventory | Import-only | Operator-supplied reports; Nmap itself is not bundled. |
| Trivy | Software and containers | Bundled | Installed 0.77.0 locally; JSON scan → HDF. |
| Syft | Software and containers | Bundled | Installed 1.58.0 locally; SBOM JSON → HDF. |
| OSV-Scanner | Software and containers | Bundled (pending) | Single binary; JSON → HDF. Version to be pinned from release evidence. |
| Gitleaks | Software and containers | Bundled | Installed 8.30.1 locally; JSON → HDF. |
| Opengrep | Software and containers | Deferred | Scanning-engine overlap; needs a pinned ruleset decision. Gap, not a pass. |
| Cosign | Supply-chain evidence | External | Signing/verification trust infrastructure; operator-supplied. |
| SLSA Verifier | Supply-chain evidence | External | Provider/attestation trust infrastructure; operator-supplied. |
| SBOM Utility | Supply-chain evidence | Deferred | Overlaps Syft SBOM generation; no separate acceptance path yet. |
| Conftest | Configuration | Bundled (pending) | Single binary; JSON → HDF. Version to be pinned. |
| Goss | Configuration | Bundled | Installed locally; JSON → HDF. |
| Checkov | Configuration | Import-only | Python distribution; accept operator-supplied JSON reports, do not bundle Python. |
| OWASP ZAP | Web, transport and email | Deferred | Heavy Java runtime; needs a controlled target environment (202). |
| testssl.sh | Web, transport and email | External | Shell + OpenSSL against an operator-supplied TLS endpoint. |
| checkdmarc | Web, transport and email | External | DNS/domain checks against operator-supplied domains. |
| Prowler | Cloud and identity | External | Cloud-provider credentials; operator-supplied. |
| Azure Quick Review | Cloud and identity | External | Azure credentials; operator-supplied. |
| go-ftw | OpenWAF and Goat | Deferred | Controlled Goat test environment belongs to 202. |
| Playwright Chromium | OpenWAF and Goat | Deferred | Browser test environment belongs to 202/204. |

## Changes and evidence

### T001–T002 (2026-12-25)

- Baseline reconciled: `dotnet test Trex.slnx` — 105 passed, 0 failed (82 + 23). After scaffolding `CyberAus.Trex.Toolchain` + `CyberAus.Trex.Toolchain.Tests` and adding both to `Trex.slnx`: 106 passed.

### T003 · Catalogue evidence (2026-12-25)

Pinned from upstream release pages (GitHub API, 2026-12-25). Local installs verified: trivy 0.77.0, syft 1.58.0, gitleaks 8.30.1, goss 0.4.10, nmap 7.98.

| Tool | Version pin | Licence | Evidence |
| --- | --- | --- | --- |
| hdf (hdf-cli in hdf-libs) | v3.9.0 (tag) | Apache-2.0 | `hdf-cli/go.mod` requires go 1.27.4; releases publish schemas only, so the image builds the CLI from source in a Go build stage and copies only the binary. |
| saf | 1.8.0 | Apache-2.0 | Deb extracted and run: `saf --version` → `@mitre/saf/1.8.0 linux-x64`. Bundled via `saf-1.8.0-amd64.deb` (`dpkg -i`). |
| trivy | 0.77.0 | Apache-2.0 | `gh api repos/aquasecurity/trivy/releases/latest` → `v0.77.0`; local `trivy --version` matches. DB cache present locally (3.4 GB). |
| syft | 1.58.0 | Apache-2.0 | Release `v1.58.0`; local matches. |
| naabu | 2.8.0 | MIT | Release `v2.8.0`. |
| conftest | 0.71.1 | Apache-2.0 | Release `v0.71.1`; LICENSE header confirms Apache-2.0. |
| osv-scanner | 2.8.1 | Apache-2.0 | Release `v2.8.1`. |
| gitleaks | 8.30.1 | MIT | Release `v8.30.1`; local matches. |
| goss | 0.4.10 | Apache-2.0 | Release `v0.4.10`; local `goss version 0.4.10`. |

**SAF conversion gap (open, T018/T020 blocker)**: SAF 1.8.0 `convert hdf2csv` and `convert hdf2asff` fail on the 200 `results-valid.json` fixture (`TypeError: evaluation.profiles is not iterable` — the HDF 3.9.0 fixture carries no `evaluation` block; adding an empty one still fails). `convert checkov2hdf` fails on minimal and enriched Checkov JSON (`Cannot read properties of undefined`). SAF is therefore bundled and version-proven but its conversion path is **not yet demonstrated**; the Checkov import uses Trex's own adapter until a SAF conversion is proven against a real input. Do not count SAF conversion as accepted.

**Heimdall Lite**: external desktop consumer; exchange evidence still pending (T018).

### T004–T008 · Readiness and packaged image (2026-12-25)

- Red: readiness tests failed 11/11 against the stub; green after implementation.
- `dotnet test Trex.slnx` — 126 passed, 0 failed (82 + 23 + 21 toolchain).
- Image `trex:201` built (`sha256:9c8fd4b4…` first build; rebuilt after fixes). Packaged fixes found by running it:
  .NET 10 runtime images are Alpine/Ubuntu only (no Debian tag) → `10.0-noble`; SAF deb tag is `1.8.0` not `v1.8.0`;
  naabu reports its version on stderr and uses `-version`; `hdf` needed ldflags version injection; the SAF wrapper
  must be symlinked, not copied.
- Live packaged readiness (clean container, isolated config, no provider accounts): hdf/saf/naabu/trivy/syft/osv-scanner/gitleaks/goss-class bundled tools `Ready` with pinned versions; conftest/goss `Misconfigured` (required setting); prowler/azure-quick-review `Misconfigured` (secret reference); import-only/external `Suggested`; deferred `Optional`. SC01 evidenced.

### T009–T015 · Execution, conversion and evidence (2026-12-25)

- Red → green throughout: runner tests 8/8, adapter tests 15/15, runner integration tests 3/3
  against real processes (python3 fixture, real gitleaks). All generated HDF documents are
  validated against the HDF 3.9.0 schemas before they count as converted; Gitleaks secrets
  never enter HDF; failed/cancelled runs retain native output under distinct evidence references.

### T016–T019 · Self-test gate and packaged acceptance (2026-12-25)

- Gate tests 5/5 (zero selections, disabled, stale version, failed conversion, all-evidenced).
- Packaged defects found and fixed by running the image: `TryAddSingleton` kept only one adapter;
  conftest/goss need intended settings; naabu/syft/osv flag shapes; DB prefetches must run as the
  runtime user; SAF exits 0 on converter errors, so the check asserts output existence and content.
- Final candidate `trex:201` `sha256:c821194a6d6e15e1f7c0f4ccdedcb6a9a2b5b02498421508701e3a03e3fcd53e`:
  `scripts/test-packaged.sh` exit 0; `toolchain self-test` PASSED with all 11 selected entries
  evidenced (9 bundled + 2 import-only). Full suite: 158 passed (82 + 24 + 52), 0 failed.
- **SAF version bridge**: SAF 1.8.0's checkov2hdf crashes when Checkov omits empty `results`
  arrays (proven against real Checkov 3.4.17 output) and emits legacy `profiles/controls` shape,
  not HDF 3.9.0. The self-test bridges by supplying empty arrays and asserts check ids survive;
  Trex's Checkov adapter is the HDF 3.9.0 path. `saf convert hdf2*` on HDF 3.9.0 documents is
  incompatible (`evaluation.profiles` missing) and is recorded as such, not as a pass.

### T021–T022 · Verification matrix and docs (2026-12-25)

- Matrix recorded in `plan.md` (T04–T06 pass; T07 partial). `docs/toolchain.md` written;
  `THIRD-PARTY-NOTICES.md` extended with the nine bundled components.

### T020 · Heimdall exchange and SC03 (2026-12-25)

Heimdall Lite is the heimdall2 frontend (the 2020 Electron app was superseded; the live
heimdall-lite.mitre.org serves this build). Built `heimdall-lite:2.15.0` from `Dockerfile.lite`
and drove it with headless Chrome (Playwright):

- **Legacy shape accepted**: SAF's `checkov2hdf` output loaded and displayed: "Failed: 7, 7
  failed out of 7 total checks", compliance 0.00%, tool/platform shown. Screenshot:
  `evidence/heimdall-legacy-loaded.png`.
- **HDF 3.9.0 rejected**: a Trex-adapter-produced HDF 3.9.0 Results document was rejected:
  "Invalid file uploaded (trex-trivy.hdf.json), no fingerprints matched." Screenshot:
  `evidence/heimdall-hdf390-rejected.png`.

**Decision (recorded)**: Heimdall Lite 2.15.0's intake does not recognise HDF 3.9.0
`baselines/requirements` documents. This is an explicitly identified incompatible path, not a
pass. Interoperability evidence for 201 rests on the HDF 3.9.0 schema suite, the HDF CLI and
the bridged SAF conversion. Heimdall display of HDF 3.9.0 documents is a **203-reporting**
follow-up (203 owns Heimdall compatibility); 202–204 are released on the packaged gate plus
this recorded limitation.

## Outstanding work

- Heimdall display of HDF 3.9.0 documents: incompatible on Heimdall Lite 2.15.0 (above) — 203.
- SAF `hdf2*` conversions on HDF 3.9.0 documents remain incompatible (above); do not count them.
- Deferred candidates (opengrep, sbom-utility, zap, go-ftw, playwright-chromium) and external
  integrations (cosign, slsa-verifier, testssl.sh, checkdmarc, prowler, azure-quick-review)
  have no acceptance path in this feature by design.

## Resume

**Complete.** Next eligible feature: 202-assessment (and 203/204 concurrently). Candidate to
re-verify after any shared-contract change: rebuild `trex:201` and rerun
`scripts/test-packaged.sh`.
