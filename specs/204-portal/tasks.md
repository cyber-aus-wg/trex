# 204-portal · Implementation tasks

[Specification](spec.md) · [Plan](plan.md) · [Checklist](checklist.md) · [Progress](../../status.md)

**Entry.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

Work in order. `T001` and similar three-digit labels are local task numbers. Two-digit labels such as `T01` are design tests. Run each red test and confirm the intended failure before its implementation. After green, refactor, rerun and record the evidence. Only independent tasks marked `[P]` within a phase may overlap. Mark completion only after verification.

For shared checks T11 and T19, mark the local result separately. When only cross-feature proof is outstanding, use **Awaiting verification**, join [integrated release](../acceptance.md#integrated-release) and then finish the checklist.

## Phase 1 · Establish scope

- [X] T001 Check the prerequisite evidence and working tree. Claim the 204 row in `status.md`. Create or resume `specs/204-portal/handoff-204.md` using the root handoff format. Record the starting revision and any decisions needed by the first task.
- [X] T002 Map the planned source and test paths in `plan.md` to the checkout. Establish the feature test project or suite, consistent project names and one-way references. Run the baseline tests and record existing failures separately.

## Phase 2 · US1 · Establish service and presentation boundaries (P1)

**204-R01 · T15 T18.** Compose the API and typed client, establish tested shared presentation state, then implement reusable controls and responsive navigation.

- [ ] T003 [US1] Red — in `tests/Trex.Api.Tests/` cover binding, invalid data, denied claims, scope checks, cancellation and exact shared service calls for configuration, tools, runs, queries and exports. Verify no credential or internal error details escape.
- [ ] T004 [US1] Compose `src/Trex.Api/` with DI, typed settings, authorisation, logging, traces, metrics, health and thin service calls. Test real host requests and compare the effect with the shared CLI operation.
- [ ] T005 [US1] Red — test client serialisation and each shared view-model method, derived counts, empty results, validation and state transitions against named data properties. Implement the typed client and shared view models in `src/Trex.Web/`.
- [ ] T006 [US1] Red — define Chromium shell and theme tests for the app bar, wizard timeline, main drawer, help and mobile navigation. Implement both layouts and verify them with published assets.
- [ ] T007 [US1] Red — add component tests for shared cards, statuses, lists, progress, coverage, empty states and dialogs. Implement controls and verify responsive interactions in Chromium.
- [ ] T008 [US1] Verify SC01 and retain the result. Tests prove validation and authorisation before side effects. Shared view models and controls render empty, ready, limited and error states.

## Phase 3 · US2 · Complete the three-step wizard (P1)

**204-R02 · T15 T16 T18.** Deliver W01–W03 and D01–D04, retained draft state, editing, authorisation acknowledgement and a single start operation.

- [ ] T009 [US2] Red — separately exercise `OrganisationViewModel`, `InfrastructureViewModel`, `ServiceCardViewModel`, `ReviewViewModel` and `WizardViewModel`. Cover every method, derived field, validation, busy and navigation state. Implement the view models and run xUnit before page work.
- [ ] T010 [US2] Red — specify W01 in Chromium with business email, suggestion, corrected website, no scheme, no website and invalid fields. Implement the reusable organisation form and W01. Verify inline feedback.
- [ ] T011 [US2] Red — test W02 for all four setup states, Add another service, review, connect, optional deferral, provider error and cancel. Implement D01–D03, the reusable infrastructure form and W02. Verify selection and no unconfirmed inclusion.
- [ ] T012 [US2] Red — test W03 summary, warnings, exclusions, Edit, Back, no acknowledgement, pending submission and duplicate click. Implement D04 and W03. Verify the exact reviewed selection reaches the API once.
- [ ] T013 [US2] Red — write the W01 → W02 → W03 → O01 navigation test with Back, Edit, Skip for now and restoration of edits. Compose routing and draft state. Check navigation to the progress route with a known run before implementing its full screen.
- [ ] T014 [US2] Verify SC02 and retain the result. All three pages pass in isolation and as a sequence, including edits and deferred services, with one recorded start.

## Phase 4 · US3 · Follow a run and open the right report (P1)

**204-R03 · T11 T15 T17 T18.** Deliver O01, P05, P04, D05, D06 and D07 with group activity, cancellation, report tabs, evidence, history and downloads.

- [ ] T015 [US3] Red — cover `AssessmentProgressViewModel` and `AssessmentGroupViewModel` with unknown percentage, elapsed time, group states, errors and partial results. Implement the view models before O01.
- [ ] T016 [US3] Red — test O01 expand details, close and reopen, View results and both D07 choices. Implement progress and confirmation. Verify cancellation retains completed evidence and records the outcome. Repeat with a real host.
- [ ] T017 [US3] Red — test `AssessmentViewModel`, summary, evidence and export models including all tabs, control links, selected content, formats and missing evidence. Implement them, then add failing P05 and D05–D06 browser cases. Implement and verify technical evidence, copy and downloads.
- [ ] T018 [US3] Red — exercise `AssessmentsViewModel`, filters, paging, active run, empty history and a report older than the latest. Implement the model. Add failing P04 browser cases, then implement the page and verify both history and latest actions.
- [ ] T019 [US3] Verify SC03 and retain the result. Reconnecting creates no duplicate run. Both confirmation paths work. Every report tab and export retains its selected assessment.

## Phase 5 · US4 · Move from a finding to a fix (P1)

**204-R04 · T15 T17 T18.** Deliver P02, P03, P06, P07 and finally P01 using the same run-specific projections and navigation described in the catalogue.

- [ ] T020 [US4] Red — test inventory and asset view models for type, severity, search, paging, dynamic properties, service and evidence tabs. Implement the view models. Add failing P02 and P03 tests, then implement and verify list, detail, export and parent navigation.
- [ ] T021 [US4] Red — test remediation list, item and detail models for distinct counts, severity, category, control references and verification availability. Implement them. Add failing P06 and P07 tests, then implement explanation, ordered steps, affected assets, evidence, export and reassessment.
- [ ] T022 [US4] Red — test `OverviewViewModel` using existing summaries and active, partial, empty and complete runs. Implement it. Add failing P01 browser tests, then implement severity cards, coverage, priority links, report download, Improve coverage, export and one-action reassessment. Verify distinct coverage and severity displays.
- [ ] T023 [US4] Verify SC04 and retain the result. Inventory, remediation and dashboard counts agree. Severity links retain their filters and all 21 findings remain accessible without duplicate asset rows.

## Phase 6 · US5 · Maintain and verify the assembled portal (P2)

**204-R05 · T15 T17 T18 T19.** Deliver P08, shared forms, tool diagnostics, help and end-to-end responsive verification. Supply the final published client and API for integrated release.

- [ ] T024 [US5] Red — test settings, tool and system models for save, discard, disabled, missing configuration, last check and diagnostics. Implement the models. Add failing P08 tests and implement the four tabs using the original wizard forms. Verify persistence after reopening.
- [ ] T025 [US5] Test all 12 routes and D01–D07 with Playwright Chromium on desktop, tablet and mobile. Verify compact steps, navigation drawer, column changes, visible actions, list access, keyboard interaction and sticky mobile wizard controls. Repair layout failures and rerun.
- [ ] T026 [US5] Write the failing integrated T19 first-use, export, reopen, reassessment and comparison test. Publish the UI and API into the 201 assembly workflow. Run on the combined candidate with real 202 and 203 services when available. Record fixture results separately and keep T19 pending until the real run.
- [ ] T027 [US5] Verify SC05 and retain the result. All twelve routes and seven dialogs have browser evidence across the specified layouts. T19 is verified against the combined candidate at integrated release.

## Phase 7 · Acceptance and handoff

- [ ] T028 Execute and record the feature verification matrix in `specs/204-portal/plan.md`. Cross-check every result against `checklist.md`. Retain any unexecuted provider, browser or integration test as pending.
- [ ] T029 Write or update the relevant operator pages under `docs/` with usage, prerequisites, errors and verification commands. Review secrets, dependencies, licensing and build outputs. Fix confirmed issues and rerun affected tests.
- [ ] T030 Reconcile `tasks.md` and `checklist.md` with the evidence. Update `specs/204-portal/handoff-204.md` and only your row of `status.md`. Record decisions, exact paths, commands, results, remaining dependencies and the next task. Verify final browser behaviour with real 202 and 203 services at [integrated release](../acceptance.md#integrated-release).

## Story traceability

| Story | Requirement | Design tests | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | 204-R01 | T15 T18 | T003–T008 | SC01 |
| US2 | 204-R02 | T15 T16 T18 | T009–T014 | SC02 |
| US3 | 204-R03 | T11 T15 T17 T18 | T015–T019 | SC03 |
| US4 | 204-R04 | T15 T17 T18 | T020–T023 | SC04 |
| US5 | 204-R05 | T15 T17 T18 T19 | T024–T027 | SC05 |
