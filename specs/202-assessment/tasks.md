# 202-assessment · Implementation tasks

[Specification](spec.md) · [Plan](plan.md) · [Checklist](checklist.md) · [Progress](../../status.md)

**Entry.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

Work in order. `T001` and similar three-digit labels are local task numbers. Two-digit labels such as `T01` are design tests. Run each red test and confirm the intended failure before its implementation. After green, refactor, rerun and record the evidence. Only independent tasks marked `[P]` within a phase may overlap. Mark completion only after verification.

For shared checks T11 and T19, mark the local result separately. When only cross-feature proof is outstanding, use **Awaiting verification**, join [integrated release](../acceptance.md#integrated-release) and then finish the checklist.

## Phase 1 · Establish scope

- [ ] T001 Check the prerequisite evidence and working tree. Claim the 202 row in `status.md`. Create or resume `specs/202-assessment/handoff-202.md` using the root handoff format. Record the starting revision and any decisions needed by the first task.
- [ ] T002 Map the planned source and test paths in `plan.md` to the checkout. Establish the feature test project or suite, consistent project names and one-way references. Run the baseline tests and record existing failures separately.

## Phase 2 · US1 · Build a reviewed inventory (P1)

**202-R01 · T08.** Reconcile approved inputs into HDF components, retain origin and confidence and map applicable requirements only to in-scope components.

- [ ] T003 [US1] Red — add missing-website, suggested-provider, approved-account, ambiguous identity, duplicated asset and exclusion cases in `tests/Trex.Assessment.Tests/`. Verify denied access or invalid scope causes no provider or tool calls.
- [ ] T004 [US1] Implement inventory reconciliation and plan selection over the 200 contracts. Preserve attribution for observed and inferred details. Represent unavailable areas explicitly. Verify planned components against the fixture set.
- [ ] T005 [US1] Red — prove a fresh run can consume saved settings with changed resource availability. Implement revalidation of the existing scope and report missing evidence without silently expanding it.
- [ ] T006 [US1] Verify SC01 and retain the result. Duplicate fixture observations produce one component with visible provenance. No excluded or merely suggested resource enters the executable plan.

## Phase 3 · US2 · Assess the selected areas (P1)

**202-R02 · T09 T10.** Cover infrastructure, web, email, cloud, identity, software, containers and resilience through the selected evidence sources. Exercise WAF behaviour separately against Goat.

- [ ] T007 [P] [US2] Red — in `tests/fixtures/assessment/infrastructure/` define expected results for authorised inventory, infrastructure, web and email evidence, including unavailable information.
- [ ] T008 [P] [US2] Red — in `tests/fixtures/assessment/providers/` define cloud, identity and backup or recovery cases with limited permissions and missing evidence.
- [ ] T009 [P] [US2] Red — in `tests/fixtures/assessment/software/` define software, dependency, container and supply-chain evidence cases, including unsupported formats.
- [ ] T010 [US2] Implement each applicable evaluator behind the shared contract, running the corresponding red cases first. Integrate the selected real adapters on controlled data. Validate the resulting HDF and reconcile component and run references.
- [ ] T011 [US2] Red — add a paired Goat fixture with a known normal workflow, a wrong-instance case and a missing observation. Implement the comparison. Verify the same benign transaction through the direct and OpenWAF paths in the controlled environment and record application-side evidence.
- [ ] T012 [US2] Verify SC02 and retain the result. Each selected area produces a traceable outcome or explicit limitation. The Goat comparison identifies the same instance and records both observed paths.

## Phase 4 · US3 · Keep a run independent of its viewer (P1)

**202-R03 · T11.** Coordinate validated plans with host-owned execution, measurable progress, cancellation, errors, history and reassessment from saved configuration.

- [ ] T013 [US3] Red — test state transitions, missing configuration, invalid authorisation, progress without an estimate, partial completion, cancellation, failure and repeated start submissions. Assert critical dispatch and cancellation calls.
- [ ] T014 [US3] Implement `AssessmentCoordinator` with host-managed execution, cancellation propagation, progress, diagnostic and result retention. Expose the same services through the CLI and contracts used by 204.
- [ ] T015 [US3] Red — test supported lifecycle writes, historical reads and failure recovery against the isolated real store. Implement adapters and rerun. Verify independence from the client in a real host.
- [ ] T016 [US3] Record host evidence for T11. Give 204 the expected lifecycle states and failure fixtures for the browser half of T11. Repeat on the assembled image at integrated release.
- [ ] T017 [US3] Verify SC03 and retain the result. Completed, partial, failed and cancelled cases match the expected outcomes. A returning client observes the original run and a reassessment leaves its history intact.

## Phase 5 · Acceptance and handoff

- [ ] T018 Execute and record the feature verification matrix in `specs/202-assessment/plan.md`. Cross-check every result against `checklist.md`. Retain any unexecuted provider, browser or integration test as pending.
- [ ] T019 Write or update the relevant operator pages under `docs/` with usage, prerequisites, errors and verification commands. Review secrets, dependencies, licensing and build outputs. Fix confirmed issues and rerun affected tests.
- [ ] T020 Reconcile `tasks.md` and `checklist.md` with the evidence. Update `specs/202-assessment/handoff-202.md` and only your row of `status.md`. Record decisions, exact paths, commands, results, remaining dependencies and the next task. Supply component, coverage and run evidence to the integrated release owner.

## Story traceability

| Story | Requirement | Design tests | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | 202-R01 | T08 | T003–T006 | SC01 |
| US2 | 202-R02 | T09 T10 | T007–T012 | SC02 |
| US3 | 202-R03 | T11 | T013–T017 | SC03 |
