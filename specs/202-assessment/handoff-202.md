# 202-assessment · Handoff

## Scope and owner

- **Feature**: 202-assessment · **Owner**: Maryanne Lynch · **Started**: 2026-12-25
- **Source revision**: `4626265` (201 verified 25 December 2026; packaged self-test passes, Heimdall
  display of HDF 3.9.0 documented as a 203 follow-up — see `../201-toolchain/handoff-201.md`) · **Candidate**: none yet

## Settled decisions

- **Naming**: `src/CyberAus.Trex.Assessment/` (namespace `CyberAus.Trex.Assessment`) and
  `tests/CyberAus.Trex.Assessment.Tests/` (namespace `CyberAus.Trex.Assessment.Tests`), following
  the CyberAus prefix rule and the 200/201 precedent. Deviation from the plan's `Trex.Assessment`
  paths recorded here.
- **Inventory**: observations from sources are reconciled by identity key into one component with
  provenance and conflicts preserved. Observations from unapproved sources stay as suggestions;
  exclusions drop observations from every source. Observed vs inferred details are kept distinct.
- **Plan**: an internal `AssessmentPlan` relates reconciled components to baseline requirements
  (applicability by component type); an HDF Plan/System JSON is built and schema-validated.
- **Evaluators**: one `IAreaEvaluator` per area (infrastructure, web, email, cloud, identity,
  software, containers, resilience) consuming converted evidence; missing or limited evidence
  yields a `Limitation` outcome, never a pass.
- **Goat**: controlled local HTTP environment exercising the same benign transaction through a
  direct path and a WAF-filtered path on the same instance; outcome rests on application-side
  evidence (response body markers), not HTTP status alone.
- **Coordinator**: host-owned background execution through `IAssessmentCoordinator`; run state
  persisted in a real JSON-file store (`IAssessmentRunStore`), duplicate submissions return the
  in-flight run, cancellation is propagated and completed evidence is retained.
- **History**: 202 implements a run history service over the run store; 203 will map it onto
  `IAssessmentHistory` (200 handoff ownership) rather than 202 inventing a second contract.

## Changes and evidence

### T001–T006 · Inventory and plan (2026-12-25)

- Baseline: 159 passed (158 prior + smoke). Red → green: `InventoryTests` 6/6,
  `PlanningTests` 3/3, `RevalidationTests` 2/2. Duplicates merge with provenance; exclusions
  apply to every source; suggestions never enter the plan; generated HDF System and Plan
  documents validate against HDF 3.9.0.

### T007–T012 · Area evaluators and Goat (2026-12-25)

- `EvaluatorTests` 11/11 against controlled fixtures in `tests/fixtures/assessment/`; evaluators
  consume the real 201 adapters. Missing or limited evidence yields `Limitation`, never a pass.
  `GoatTests` 6/6, including a real HTTP exchange against a local controlled Goat stand-in
  (direct and WAF paths, same instance, body-marker evidence).

### T013–T017 · Coordinator, store, CLI (2026-12-25)

- `CoordinatorTests` 6/6, `RunStoreTests` 4/4. Host-owned background runs, duplicate-submission
  guard, cancellation and partial retention proven; real CLI host session recorded
  (`assess run` → 8 groups Failed on empty evidence, `assess status` text and JSON verified).
- Full suite: 197 passed (82 + 52 + 39 + 24), 0 failed.

## Outstanding work

- **Browser half of T11 (CHK012 open)**: closing and reopening a browser during execution is
  204's half. The host side (run state in the store, reconnect by id, cancel) is proven; the
  portal integration lands at integrated release.
- **Live tool evidence wiring**: the coordinator takes an evidence-provider seam defaulting to
  empty evidence, so CLI runs currently report limitations until 201 tool runs are wired into
  it. Evaluators are proven against controlled evidence via the real adapters.
- **Real Goat**: the comparison is proven against a local controlled stand-in. The real Goat
  application environment remains a 204/integrated-release check.
- Provider permissions, supported resource sets and conflict-resolution rules beyond the
  fixtures are recorded as unverified (plan decision boundary); no permissions are inferred.

## Resume

**Next**: integrated release (T11 browser half with 204; live evidence wiring; real Goat).
202 is complete except the shared T11 browser proof. Candidate to re-verify after any
shared-contract change: `dotnet test Trex.slnx` plus a CLI host session as above.
