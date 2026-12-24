# 202-assessment · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Feature scope](../../design/Trex-design.md#feature-decomposition)

1. Never extend the approved boundary because a provider or inventory item was suggested. Exclusions apply to every contributing source.
2. Distinguish source observations and inferences. Preserve provenance when reconciling components.
3. A missing, cancelled or failed contribution cannot produce a passing result. Keep completed evidence linked to the original run.

## Review boundary

Own the HDF system, plan application, coordination and execution outcomes. Consume the 201 integrations and the agreed baseline fixtures. Use report and provider data for defensive auditing. Neither remediation changes nor exploit execution belong here. Record the evidence for these rules in `handoff-202.md` and the [review checklist](checklist.md). If an upstream contract changes, reopen the tests that rely on it.
