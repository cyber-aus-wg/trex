# 200-foundation · Acceptance checklist

24 December 2026 · Review against evidence. Leave unverified items open.

- [ ] CHK001 Confirm the [specification](spec.md) matches the named feature, design IDs, explicit exclusions and [local constitution](constitution-part.md). Review the [plan](plan.md) against actual dependencies and the global constitution.
- [ ] CHK002 Verify the chosen public names, project paths, data ownership and dependency direction. Document any open decision before the dependent implementation.
- [ ] CHK003 Keep HDF wire names, optionality, native identifiers and document relationships schema-derived. Generated code must be reproducible.
- [ ] CHK004 Keep durable settings and original assessment records independent of transient display and process state.
- [ ] CHK005 The CLI and later API must use shared service contracts. Domain behaviour cannot live in a parser.
- [ ] CHK006 US1 · 200-R01 · T003–T007 — All eight valid document families survive validation and round-trip. Invalid fixtures fail at the intended boundary.
- [ ] CHK007 US2 · 200-R02 · T008–T012 — Valid settings survive a restart. Invalid inputs do not call a protected dependency or overwrite the last valid configuration.
- [ ] CHK008 US3 · 200-R03 · T013–T016 — A process test proves a valid configuration path, a rejected request and exactly one dispatch for a valid service call.
- [ ] CHK009 T01 — Generate the C# representations. Deserialise and reserialise representative instances of all eight HDF types. Validate both the source and round-tripped documents and check that their meaning and relationships survive.
- [ ] CHK010 T02 — Exercise valid and invalid configuration, malformed documents and missing required data. Confirm that errors are reported before dependent operations proceed.
- [ ] CHK011 T03 — Verify CLI configuration and shared service contracts. Exercise expected interactions and failure paths using xUnit.
- [ ] CHK012 Review red and green evidence, full rerun and any real integration results. Confirm no mock or skipped check is counted as acceptance.
- [ ] CHK013 Check that usage and diagnostics are documented, dependency and security findings are resolved or explicitly open, and no raw sensitive data is staged.
- [ ] CHK014 Check [tasks](tasks.md) against the actual changes. Remove leftover sample text. Confirm `handoff-200.md`, [status](../../status.md) and the next checkpoint agree.
