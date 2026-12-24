# 204-portal · Acceptance checklist

24 December 2026 · Review against evidence. Leave unverified items open.

- [ ] CHK001 Confirm the [specification](spec.md) matches the named feature, design IDs, explicit exclusions and [local constitution](constitution-part.md). Review the [plan](plan.md) against actual dependencies and the global constitution.
- [ ] CHK002 Verify the chosen public names, project paths, data ownership and dependency direction. Document any open decision before the dependent implementation.
- [ ] CHK003 Keep the host responsible for authorisation, execution and durable records. Never rely on hidden browser controls to enforce scope.
- [ ] CHK004 Keep setup state, execution outcome, severity and coverage distinct. Support missing connections and partial results.
- [ ] CHK005 Prove each wizard step independently before its navigation sequence. Preserve draft choices and prevent duplicate starts.
- [ ] CHK006 US1 · 204-R01 · T003–T008 — Tests prove validation and authorisation before side effects. Shared view models and controls render empty, ready, limited and error states.
- [ ] CHK007 US2 · 204-R02 · T009–T014 — All three pages pass in isolation and as a sequence, including edits and deferred services, with one recorded start.
- [ ] CHK008 US3 · 204-R03 · T015–T019 — Reconnecting creates no duplicate run. Both confirmation paths work. Every report tab and export retains its selected assessment.
- [ ] CHK009 US4 · 204-R04 · T020–T023 — Inventory, remediation and dashboard counts agree. Severity links retain their filters and all 21 findings remain accessible without duplicate asset rows.
- [ ] CHK010 US5 · 204-R05 · T024–T027 — All twelve routes and seven dialogs have browser evidence across the specified layouts. T19 is verified against the combined candidate at integrated release.
- [ ] CHK011 T11 — Close and reopen the browser during execution. Confirm that the same assessment continues. Exercise cancellation, failure and partial completion and verify retained results.
- [ ] CHK012 T15 — Test each view model's validation, derived values, selections and actions in xUnit. Verify API operations call the expected services and do not duplicate assessment behaviour.
- [ ] CHK013 T16 — Test W01, W02 and W03 individually in Chromium, then as a sequence. Cover website suggestion and override, no website, deferred connections, Back, Edit, scope review, authorisation and duplicate-start prevention.
- [ ] CHK014 T17 — Exercise O01 and P01–P08, including empty and partial states. Verify filters, paging, parent navigation, dialogs, downloads, settings persistence, discarded changes and tool diagnostics.
- [ ] CHK015 T18 — Verify desktop, tablet and mobile layouts in Chromium. Confirm the wizard, navigation, primary actions, findings and evidence remain usable at each layout.
- [ ] CHK016 T19 — Start from a fresh installation. Complete setup and an assessment, review a priority action, follow it to an asset and its evidence, and export the report. Reopen Trex, reassess with the saved configuration, compare the results and reopen the original report.
- [ ] CHK017 Review red and green evidence, full rerun and any real integration results. Confirm no mock or skipped check is counted as acceptance.
- [ ] CHK018 Check that usage and diagnostics are documented, dependency and security findings are resolved or explicitly open, and no raw sensitive data is staged.
- [ ] CHK019 Check [tasks](tasks.md) against the actual changes. Remove leftover sample text. Confirm `handoff-204.md`, [status](../../status.md) and the next checkpoint agree.
