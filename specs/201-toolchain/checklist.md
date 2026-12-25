# 201-toolchain · Acceptance checklist

24 December 2026 · Review against evidence. Leave unverified items open.

- [x] CHK001 Confirm the [specification](spec.md) matches the named feature, design IDs, explicit exclusions and [local constitution](constitution-part.md). Review the [plan](plan.md) against actual dependencies and the global constitution.
- [x] CHK002 Verify the chosen public names, project paths, data ownership and dependency direction. Document any open decision before the dependent implementation.
- [x] CHK003 Account for the complete selected set. A version check, a missing provider, a mock or a passing negative test cannot qualify an integration.
- [x] CHK004 Keep import-only support distinct from included third-party software. Retain licence, version and format evidence.
- [x] CHK005 Accept interoperability only after a real exchange. Retain the source when a parser or converter fails.
- [x] CHK006 US1 · 201-R01 · T003–T008 — All catalogue entries have an explicit disposition and the packaged readiness tests distinguish each documented unavailable state.
- [x] CHK007 US2 · 201-R02 · T009–T015 — Every selected path has a successful controlled case and relevant failure cases. No failed conversion or cancellation creates a successful assessment result.
- [x] CHK008 US3 · 201-R03 · T016–T020 — The [toolchain acceptance record](../acceptance.md#toolchain-acceptance) reconciles the selection with individual and combined successes on the same candidate.
- [x] CHK009 T04 — Start the actual Docker image. Check tool availability, dependencies, versions, enablement and configuration. Exercise the diagnostic paths for missing or misconfigured tools.
- [x] CHK010 T05 — Run every selected integration on a representative controlled input. Exercise import-only paths with representative files. Confirm native report collection, applicable HDF conversion, validation and attribution.
- [x] CHK011 T06 — Exercise invalid output, failed conversion, tool failure and cancellation. Verify that results already collected remain accessible and the failed part is visible.
- [x] CHK012 T07 — Run the full toolchain self-test from the packaged runtime. Verify the selected HDF and SAF conversions and comparisons, and test an actual exchange with the intended Heimdall consumer. Identify any incompatible path explicitly.
- [x] CHK013 Review red and green evidence, full rerun and any real integration results. Confirm no mock or skipped check is counted as acceptance.
- [x] CHK014 Check that usage and diagnostics are documented, dependency and security findings are resolved or explicitly open, and no raw sensitive data is staged.
- [x] CHK015 Check [tasks](tasks.md) against the actual changes. Remove leftover sample text. Confirm `handoff-201.md`, [status](../../status.md) and the next checkpoint agree.
