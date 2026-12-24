# 200-foundation · Implementation tasks

[Specification](spec.md) · [Plan](plan.md) · [Checklist](checklist.md) · [Progress](../../status.md)

**Entry.** No feature prerequisites. Start with the saved design and the public repository constitution.

Work in order. `T001` and similar three-digit labels are local task numbers. Two-digit labels such as `T01` are design tests. Run each red test and confirm the intended failure before its implementation. After green, refactor, rerun and record the evidence. Only independent tasks marked `[P]` within a phase may overlap. Mark completion only after verification.

## Phase 1 · Establish scope

- [ ] T001 Check the prerequisite evidence and working tree. Claim the 200 row in `status.md`. Create or resume `specs/200-foundation/handoff-200.md` using the root handoff format. Record the starting revision and any decisions needed by the first task.
- [ ] T002 Map the planned source and test paths in `plan.md` to the checkout. Establish the feature test project or suite, consistent project names and one-way references. Run the baseline tests and record existing failures separately.

## Phase 2 · US1 · Exchange native HDF (P1)

**200-R01 · T01 T02.** Support generation, loading, validation and semantic round-trip for all eight listed HDF types.

- [ ] T003 [US1] Red — in `tests/Trex.Tests/` parameterise the eight document families using independent known-valid and invalid fixtures. Assert required fields, enums, nested relationships, omitted optional values and the event representation.
- [ ] T004 [US1] Record schema release, source and licence. Automate repeatable generation under `scripts/`. Generate shared types in `src/Trex/`. Keep generator inputs and generated output distinguishable.
- [ ] T005 [US1] Implement loading, schema validation and serialisation. Revalidate output independently and compare semantic values rather than JSON property ordering. Regenerate twice and inspect differences.
- [ ] T006 [US1] Red — add an invalid nested requirement and a malformed change event. Verify diagnostic attribution without passing invalid data downstream. Implement the handling and rerun.
- [ ] T007 [US1] Verify SC01 and retain the result. All eight valid document families survive validation and round-trip. Invalid fixtures fail at the intended boundary.

## Phase 3 · US2 · Reuse reviewed configuration (P1)

**200-R02 · T02 T03.** Define validated configuration and execution contracts, then prove the supported behaviour of the durable configuration adapter.

- [ ] T008 [US2] Red — test `Configuration`, `ToolConfiguration` and `ToolExecution` construction, supported serialisation, applicable naming or Id/Key conventions, nested validation and invalid combinations. Include no website, scheme-free website, explicit correction, scope and exclusions.
- [ ] T009 [US2] Implement shared types and validation in `src/Trex/`. Separate secret references from ordinary settings. Define service and persistence contracts with only the supported operations.
- [ ] T010 [US2] Red — test the configuration workflow with substitutes. Verify validation and authorisation precede writes, a failed write is reported, and cancellation is observed. Implement the service.
- [ ] T011 [US2] Red — exercise the supported CRUD and lookup behaviour against an isolated real provider. Cover persistence after disposal and reopen, invalid replacement and missing data. Implement the provider in `src/CyberAus.Trex.Services/` for CLI and API reuse and rerun the same contract suite. Document schema migration steps only if applicable.
- [ ] T012 [US2] Verify SC02 and retain the result. Valid settings survive a restart. Invalid inputs do not call a protected dependency or overwrite the last valid configuration.

## Phase 4 · US3 · Exercise the CLI boundary (P2)

**200-R03 · T03.** Compose the CLI host, shared operation interfaces and diagnostics. Expose the extension points required for subsequent execution, progress and cancellation.

- [ ] T013 [US3] Red — specify CLI binding, validation errors, dispatch counts, cancellation propagation and separate diagnostic output in `tests/Trex.Cli.Tests/`. Test DI and options failures as well as a healthy start.
- [ ] T014 [US3] Implement the thin CLI host, configured options, DI registrations, structured logging and operation telemetry. Test that invalid input and denied access do not invoke the underlying service. Avoid success responses for unavailable operations.
- [ ] T015 [US3] Run compiled-process tests with the real configuration provider. Verify restart and sanitised diagnostics. Publish the operation boundaries, example invocations and fixture locations for 201.
- [ ] T016 [US3] Verify SC03 and retain the result. A process test proves a valid configuration path, a rejected request and exactly one dispatch for a valid service call.

## Phase 5 · Acceptance and handoff

- [ ] T017 Execute and record the feature verification matrix in `specs/200-foundation/plan.md`. Cross-check every result against `checklist.md`. Retain any unexecuted provider, browser or integration test as pending.
- [ ] T018 Write or update the relevant operator pages under `docs/` with usage, prerequisites, errors and verification commands. Review secrets, dependencies, licensing and build outputs. Fix confirmed issues and rerun affected tests.
- [ ] T019 Reconcile `tasks.md` and `checklist.md` with the evidence. Update `specs/200-foundation/handoff-200.md` and only your row of `status.md`. Record decisions, exact paths, commands, results, remaining dependencies and the next task. Make 201 ready once the foundation is verified.

## Story traceability

| Story | Requirement | Design tests | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | 200-R01 | T01 T02 | T003–T007 | SC01 |
| US2 | 200-R02 | T02 T03 | T008–T012 | SC02 |
| US3 | 200-R03 | T03 | T013–T016 | SC03 |
