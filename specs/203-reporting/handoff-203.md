# 203-reporting · Handoff

## Scope and owner

- **Feature**: 203-reporting · **Owner**: Maryanne Lynch · **Started**: 2026-12-25
- **Source revision**: `4626265` (201 verified 25 December 2026; 202 implemented, awaiting only the
  204 browser half of T11) · **Candidate**: none yet

## Settled decisions

- **Naming**: `src/CyberAus.Trex.Reporting/` (namespace `CyberAus.Trex.Reporting`) and
  `tests/CyberAus.Trex.Reporting.Tests/` (namespace `CyberAus.Trex.Reporting.Tests`), following
  the CyberAus prefix rule. Deviation from the plan's `Trex.Reporting` paths recorded here.
- **Inputs**: reporting consumes validated HDF Baseline/System/Plan/Results documents (from 202
  or agreed fixtures) via a run-document store. No separate finding store. Every projection
  traces back to component, requirement, run and source.
- **Counts**: findings, actions and distinct affected assets are always counted separately.
  Grouping by corrective action retains individual evidence. Missing coverage is a limitation,
  never a pass or a fix.
- **Exports**: HDF JSON is the schema-validated source of truth; HTML, CSV and a hand-rolled
  minimal PDF are presentations of the same projection. Unsupported format/content combinations
  are rejected, not silently downgraded.
- **Heimdall**: Heimdall Lite 2.15.0 accepts the legacy `profiles/controls` shape only (201
  evidence). 203's Heimdall export converts HDF 3.9.0 results to that legacy shape and is
  verified against the real viewer.

## Changes and evidence

### T001–T006 · Projections and history (2026-12-25)

- Baseline: 198 passed. Red → green: `RunDocumentTests` 5/5, `HistoryTests` 2/2. All four HDF
  inputs validate before projection; summary and coverage agree across detail and history;
  storing a newer run never changes an earlier projection.

### T007–T012 · Corrective actions and comparison (2026-12-25)

- `ActionsTests` 4/4: the controlled example gives exactly one `apply-os-updates` action,
  21 findings, 8 distinct assets; shared assets appear under several actions; counts stay
  separate. `ComparisonTests` 6/6: fixed, regressed, new, absent and updated classified per
  (requirement, resource); generated HDF Comparison and change events validate.

### T013–T016 · Exports and Heimdall exchange (2026-12-25)

- `ExportTests` 8/8: HDF JSON validates; HTML/CSV/PDF inspected by content; evidence-in-PDF
  refused rather than silently dropped; HTML escapes hostile fixture content.
- Heimdall Lite 2.15.0 (built from `Dockerfile.lite`) loaded the legacy export from
  `HeimdallExportConverter` and displayed 22 failed checks, matching the source.
  Screenshot: `evidence/heimdall-run1-legacy-loaded.png`.
- Full suite: 223 passed (82 + 52 + 39 + 26 + 24), 0 failed.

## Outstanding work

- The Heimdall legacy conversion is lossy by design (snake_case results, no HDF 3.9.0
  extensions); HDF 3.9.0 exports remain authoritative. Native HDF comparison via SAF remains
  incompatible with HDF 3.9.0 documents (201 evidence); Trex's comparison service is the path.
- Portal presentation of these projections belongs to 204 (shapes published here).
- Approved Australian baseline content and severity/action mappings beyond the fixtures are
  recorded as unverified (plan decision boundary); no thresholds or scores were invented.

## Resume

**Complete.** Next eligible: 204-portal (and integrated release once 204 lands). Re-verify
after shared-contract changes with `dotnet test Trex.slnx`.
