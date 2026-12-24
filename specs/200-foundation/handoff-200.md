# 200-foundation · Handoff

## Scope and owner

- **Feature**: 200-foundation · **Owner**: Maryanne Lynch · **Timestamp**: 2026-12-24
- **Source revision**: started from `78cc8b4` · **Candidate**: `dc8da9a`, on `main` and `experimental` at origin
- The repository now uses SHA-256 object IDs, matching origin. The initial commit was `67d9d08` in the earlier SHA-1 copy.

## Settled decisions

- **Projects**: `src/CyberAus.Trex/` (`netstandard2.1`), `src/CyberAus.Trex.Services/` and `src/Trex.Cli/` (`net10.0`).
  The plan names `src/Trex/` and namespace `Trex`; the existing `CyberAus.Trex` names were kept.
- **HDF**: release `v3.9.0` of `mitre/hdf-libs` (commit `11deec4`), Apache-2.0, bundled schemas vendored unchanged.
- **Generation**: validators by Corvus `generatejsonschematypes` 5.8.15 (V5, evaluator only); C# models by
  `quicktype-core` 23.2.6 with the post-processing in `scripts/hdf-codegen/models.mjs`. Full Corvus types were
  rejected as too large (22 to 25 MB per document type). JsonSchema.Net was rejected for its maintenance-fee EULA.
- **Model limits**: schema unions are merged into one class. Date-times and UUIDs are strings.
  `ComponentDiff.Before/After` and `BillOfMaterials.License` are `JsonElement`, to keep absent and null distinct.
  The validators, not the classes, enforce the schema.
- **Provider**: one JSON file, envelope `schemaVersion: 1`, atomic replace, owner-only on Unix. No migration needed.
- **CLI syntax and exit codes**: see `docs/foundation.md`.
- **Configuration contract**: installed and configured state is no longer part of saved settings
  (`ToolReadiness` holds it), so a deferred or missing tool does not invalidate a configuration.
  Secrets are references only.
- **Downstream**: 201 implements `IToolchainVerifier`, `IToolRunner`, `IEvidenceStore`; 202 `IAssessmentCoordinator`;
  203 `IAssessmentHistory`. The Docker ignore rules were removed from `.gitignore` so 201 can commit a Dockerfile.

## Changes and evidence

T001 to T019 complete (SC01, SC02, SC03; design tests T01, T02, T03).

**Starting state** (reconciled): tests existed although the earlier handoff said none did; 20 of 101 failed.
The HDF classes did not correspond to the HDF schemas, and the tool and assessment services returned
simulated success. Those were replaced, along with their tests and the invented fixtures.

| Step | Observed result |
| --- | --- |
| US1 red (stubbed serialiser) | 41 failed, 27 passed |
| US2 red (stubbed validator, service, provider) | 39 failed, 43 passed |
| US3 red (stubbed CLI and dispatch) | 23 failed, 0 passed |
| `dotnet test Trex.slnx` | 105 passed (82 + 23), 0 failed, 0 skipped |
| `scripts/verify-hdf.sh` | Two regenerations identical and equal to committed output; 8 emitted documents pass Python jsonschema 4.19.2 |
| Round-trip of hdf-libs example documents (one-off, harness not retained) | 264 schema-valid documents, 0 differences |
| `dotnet list Trex.slnx package --vulnerable --include-transitive` | No vulnerable packages |
| Manual CLI session on the built binary | Save, show, delete succeed; tool and assessment commands exit 3 |

The acceptance checklist was reviewed by the implementer; no independent review has been done.

## Outstanding work

- Not run: Windows or macOS; an operating-system interrupt against the compiled CLI (cancellation is tested
  in process); interoperability with the HDF CLI, SAF or Heimdall (201).
- `.specify/feature.json` points Spec Kit scripts at `.specify/feature/200-foundation/`, an older copy of this
  folder. `specs/200-foundation/` is authoritative and is the one updated.

## Resume

**Next**: 201-toolchain T001. **Prerequisites**: this feature, at `dc8da9a` or later.
**Setup**: `tools/setup-dev-tools.sh --with-docker`.
**Files needed**: `specs/201-toolchain/`, `docs/foundation.md`, `src/CyberAus.Trex/Services.cs`.
