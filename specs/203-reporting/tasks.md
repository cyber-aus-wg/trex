# 203-reporting · Implementation tasks

[Specification](spec.md) · [Plan](plan.md) · [Checklist](checklist.md) · [Progress](../../status.md)

**Entry.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

Work in order. `T001` and similar three-digit labels are local task numbers. Two-digit labels such as `T01` are design tests. Run each red test and confirm the intended failure before its implementation. After green, refactor, rerun and record the evidence. Only independent tasks marked `[P]` within a phase may overlap. Mark completion only after verification.

## Phase 1 · Establish scope

- [X] T001 Check the prerequisite evidence and working tree. Claim the 203 row in `status.md`. Create or resume `specs/203-reporting/handoff-203.md` using the root handoff format. Record the starting revision and any decisions needed by the first task.
- [X] T002 Map the planned source and test paths in `plan.md` to the checkout. Establish the feature test project or suite, consistent project names and one-way references. Run the baseline tests and record existing failures separately.

## Phase 2 · US1 · Explain the assessment (P1)

**203-R01 · T12.** Apply available baseline references, project results and inventory, and compute separate scope, severity and coverage summaries for a selected run.

- [X] T003 [US1] Red — create known HDF baseline, system, plan and result fixtures in `tests/fixtures/reporting/`. Assert per-component, requirement, severity, complete, partial, unknown and excluded outcomes.
- [X] T004 [US1] Represent authorised baseline content as HDF and validate references. Implement evaluation and query projections for inventory, history, technical details, selected evidence and summary. Test filters and paging against known totals.
- [X] T005 [US1] Red — test two stored runs with different outcomes and an unavailable component. Implement historical isolation and verify repeated calls do not change earlier projections.
- [X] T006 [US1] Verify SC01 and retain the result. The expected group and severity counts agree across detail, summary and historical queries. No unknown group is presented as passed.

## Phase 3 · US2 · Turn findings into corrective work (P1)

**203-R02 · T12.** Group by supported corrective guidance, retain explanations, steps, controls, references and evidence, and support searching and filtering without conflating counts.

- [X] T007 [US2] Red — verify grouping, distinct asset identity, shared assets across actions, severity filters, category filters, search and complete evidence links. Include missing guidance and no amendments.
- [X] T008 [US2] Implement corrective projections in `src/Trex.Reporting/`. Derive priority actions and control links from the supported data. Keep related POA&M milestones distinct. Test agreement between filtered details, overview and complete counts.
- [X] T009 [US2] Verify SC02 and retain the result. The controlled example gives exactly one action, eight distinct assets and 21 accessible findings. Every drill-down agrees with the source.

## Phase 4 · US3 · Compare evidence after changes (P2)

**203-R03 · T13.** Use the accepted HDF comparison path and change events for comparable results. Preserve context when coverage or baseline content changes.

- [X] T010 [US3] Red — cover the five change cases, changed coverage, a single run, non-equivalent inputs and original-document preservation in `tests/Trex.Reporting.Tests/`.
- [X] T011 [US3] Implement the comparison service. Retain prior and current references and document limits on interpretation. Verify outputs against the actual 201 comparison integration.
- [X] T012 [US3] Verify SC03 and retain the result. New, absent, updated, fixed and regressed fixtures are classified correctly. The first report is available without comparison data.

## Phase 5 · US4 · Download the selected report (P2)

**203-R04 · T14.** Support applicable PDF, HTML, CSV and HDF JSON outputs, evidence inclusion where available, remediation export and actual Heimdall exchange.

- [X] T013 [US4] Red — define the content and format matrix, evidence inclusion and omission, unsupported requests, history selection, partial coverage and sanitisation tests. Verify actual content rather than file extensions.
- [X] T014 [US4] Implement `ReportGenerator`, evidence package references and format-specific writers. Test exported PDF and HTML readability, CSV fields and counts, and HDF schema compatibility using independent readers.
- [X] T015 [US4] Verify the actual supported Heimdall path with known HDF evidence. Compare identifiers, severity, outcomes and coverage with the source. Retain sanitised proof of the exchange.
- [X] T016 [US4] Verify SC04 and retain the result. Each supported file opens in its intended reader and agrees with the selected run. The HDF output validates and the actual viewer exchange succeeds.

## Phase 6 · Acceptance and handoff

- [X] T017 Execute and record the feature verification matrix in `specs/203-reporting/plan.md`. Cross-check every result against `checklist.md`. Retain any unexecuted provider, browser or integration test as pending.
- [X] T018 Write or update the relevant operator pages under `docs/` with usage, prerequisites, errors and verification commands. Review secrets, dependencies, licensing and build outputs. Fix confirmed issues and rerun affected tests.
- [X] T019 Reconcile `tasks.md` and `checklist.md` with the evidence. Update `specs/203-reporting/handoff-203.md` and only your row of `status.md`. Record decisions, exact paths, commands, results, remaining dependencies and the next task. Supply the fixture and real-run comparison and export evidence to the release owner.

## Story traceability

| Story | Requirement | Design tests | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | 203-R01 | T12 | T003–T006 | SC01 |
| US2 | 203-R02 | T12 | T007–T009 | SC02 |
| US3 | 203-R03 | T13 | T010–T012 | SC03 |
| US4 | 203-R04 | T14 | T013–T016 | SC04 |
