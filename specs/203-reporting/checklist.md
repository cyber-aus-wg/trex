# 203-reporting · Acceptance checklist

24 December 2026 · Review against evidence. Leave unverified items open.

- [ ] CHK001 Confirm the [specification](spec.md) matches the named feature, design IDs, explicit exclusions and [local constitution](constitution-part.md). Review the [plan](plan.md) against actual dependencies and the global constitution.
- [ ] CHK002 Verify the chosen public names, project paths, data ownership and dependency direction. Document any open decision before the dependent implementation.
- [ ] CHK003 Keep findings, actions and affected components separate in every total. Grouping must retain individual evidence.
- [ ] CHK004 Preserve the selected historical run across queries, comparisons, technical views and downloads.
- [ ] CHK005 Missing coverage cannot establish a fix. Recommendations cannot be represented as work already performed.
- [ ] CHK006 US1 · 203-R01 · T003–T006 — The expected group and severity counts agree across detail, summary and historical queries. No unknown group is presented as passed.
- [ ] CHK007 US2 · 203-R02 · T007–T009 — The controlled example gives exactly one action, eight distinct assets and 21 accessible findings. Every drill-down agrees with the source.
- [ ] CHK008 US3 · 203-R03 · T010–T012 — New, absent, updated, fixed and regressed fixtures are classified correctly. The first report is available without comparison data.
- [ ] CHK009 US4 · 203-R04 · T013–T016 — Each supported file opens in its intended reader and agrees with the selected run. The HDF output validates and the actual viewer exchange succeeds.
- [ ] CHK010 T12 — Reconcile the inventory, severity counts, report, actions and individual evidence against the same fixture. For 21 related findings across eight devices, verify one grouped action, eight distinct devices and 21 accessible findings.
- [ ] CHK011 T13 — Compare two runs with known changes. Verify that a previously failing requirement that now passes is distinguishable from one no longer assessed.
- [ ] CHK012 T14 — Validate report content, selected run, applicable formats, evidence inclusion and HDF JSON. Confirm technical and human-readable outputs agree.
- [ ] CHK013 Review red and green evidence, full rerun and any real integration results. Confirm no mock or skipped check is counted as acceptance.
- [ ] CHK014 Check that usage and diagnostics are documented, dependency and security findings are resolved or explicitly open, and no raw sensitive data is staged.
- [ ] CHK015 Check [tasks](tasks.md) against the actual changes. Remove leftover sample text. Confirm `handoff-203.md`, [status](../../status.md) and the next checkpoint agree.
