# 201-toolchain · Implementation tasks

[Specification](spec.md) · [Plan](plan.md) · [Checklist](checklist.md) · [Progress](../../status.md)

**Entry.** 200 is verified, including the HDF fixture suite, configuration restart and CLI service dispatch. Read the 200 handoff.

Work in order. `T001` and similar three-digit labels are local task numbers. Two-digit labels such as `T01` are design tests. Run each red test and confirm the intended failure before its implementation. After green, refactor, rerun and record the evidence. Only independent tasks marked `[P]` within a phase may overlap. Mark completion only after verification.

## Phase 1 · Establish scope

- [ ] T001 Check the prerequisite evidence and working tree. Claim the 201 row in `status.md`. Create or resume `specs/201-toolchain/handoff-201.md` using the root handoff format. Record the starting revision and any decisions needed by the first task.
- [ ] T002 Map the planned source and test paths in `plan.md` to the checkout. Establish the feature test project or suite, consistent project names and one-way references. Run the baseline tests and record existing failures separately.

## Phase 2 · US1 · Check the packaged installation (P1)

**201-R01 · T04.** Package the selected runtime and expose version, installation, enablement, configuration, last check and meaningful diagnostic state per entry.

- [ ] T003 [US1] Review each candidate in `spec.md`. Record integration role, source, selected version, dependencies, redistribution rights for code and data, notices, supported input, conversion and disposition in the 201 handoff. Keep externally supplied reports separate.
- [ ] T004 [US1] Red — test readiness with missing binary, missing dependency, disabled entry, configuration needed, incompatible version, healthy and failed cases in `tests/Trex.Toolchain.Tests/`.
- [ ] T005 [US1] Implement catalogue and readiness checks through the shared contracts. Register CLI operations and sanitise errors. Cover invalid configuration before tool dispatch.
- [ ] T006 [US1] Red — define the packaged startup, inventory, health, build-context and missing-setting tests. Confirm failure against an incomplete candidate.
- [ ] T007 [US1] Implement `Dockerfile` and publishing scripts using compiled output and runtime assets only. Account for runtime libraries and notices. Run the installed CLI in an isolated container, inspect image contents and verify the expected readiness diagnostics.
- [ ] T008 [US1] Verify SC01 and retain the result. All catalogue entries have an explicit disposition and the packaged readiness tests distinguish each documented unavailable state.

## Phase 3 · US2 · Collect usable evidence (P1)

**201-R02 · T05 T06.** Exercise Validate, Prepare, Execute, Collect, Parse and Report for the applicable integration role, preserving attribution and error state.

- [ ] T009 [US2] Red — specify lifecycle ordering and interaction counts for a controlled executable and an import-only adapter. Verify cancellation, output collection, invalid input, execution error, partial output and cross-run isolation.
- [ ] T010 [US2] Implement shared runner, cancellation, progress, outcome and collection contracts. Exercise the real process boundary on harmless fixture operations. Emit sanitised structured diagnostics, duration, success and failure.
- [ ] T011 [P] [US2] Red — add per-format native import cases in `tests/fixtures/tools/import/` with expected component links and invalid input. Cover report-only integrations without the originating software.
- [ ] T012 [P] [US2] Red — add per-format conversion cases in `tests/fixtures/tools/conversion/` including unsupported versions, invalid HDF and preservation of native originals.
- [ ] T013 [US2] Implement the selected adapters against those fixtures. Use existing conversion paths where compatible. Check each actual output against the 200 schema suite and verify retained originals are unchanged.
- [ ] T014 [US2] Exercise actual storage and cancellation with mixed successful and failed contributors. Verify diagnostic and evidence references still belong to the right run. Update the per-entry evidence record.
- [ ] T015 [US2] Verify SC02 and retain the result. Every selected path has a successful controlled case and relevant failure cases. No failed conversion or cancellation creates a successful assessment result.

## Phase 4 · US3 · Accept the full toolchain (P1)

**201-R03 · T07.** Provide a repeatable whole-toolchain check with explicit evidence for each integration, comparisons, applicable HDF and SAF conversions and the intended Heimdall exchange.

- [ ] T016 [US3] Red — test gate rejection for zero selections, missing evidence, stale versions, skipped tools, substituted mock results, incompatible formats and a chain that passes only as individual tests.
- [ ] T017 [US3] Implement the CLI self-test and verification summary. Compare the fixed selection to results for that candidate. Include the documented import-only roles and separately enabled integrations in their intended configurations.
- [ ] T018 [US3] Run actual HDF validation, conversion, supported SAF exchange and comparison of known documents. Open the intended export with the selected Heimdall consumer. Verify expected component, outcome and evidence, and document any version bridge. Do not assert equivalence from a successful process exit alone.
- [ ] T019 [US3] Run the full packaged self-test, scan the actual candidate, repair defects and repeat after changes. Record exact image identity, versions, commands and sanitised observed results. Leave dependent rows waiting until every required acceptance item has evidence.
- [ ] T020 [US3] Verify SC03 and retain the result. The [toolchain acceptance record](../acceptance.md#toolchain-acceptance) reconciles the selection with individual and combined successes on the same candidate.

## Phase 5 · Acceptance and handoff

- [ ] T021 Execute and record the feature verification matrix in `specs/201-toolchain/plan.md`. Cross-check every result against `checklist.md`. Retain any unexecuted provider, browser or integration test as pending.
- [ ] T022 Write or update the relevant operator pages under `docs/` with usage, prerequisites, errors and verification commands. Review secrets, dependencies, licensing and build outputs. Fix confirmed issues and rerun affected tests.
- [ ] T023 Reconcile `tasks.md` and `checklist.md` with the evidence. Update `specs/201-toolchain/handoff-201.md` and only your row of `status.md`. Record decisions, exact paths, commands, results, remaining dependencies and the next task. Release 202–204 only after the [packaged gate](../acceptance.md#toolchain-acceptance) passes.

## Story traceability

| Story | Requirement | Design tests | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | 201-R01 | T04 | T003–T008 | SC01 |
| US2 | 201-R02 | T05 T06 | T009–T015 | SC02 |
| US3 | 201-R03 | T07 | T016–T020 | SC03 |
