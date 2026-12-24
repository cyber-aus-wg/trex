# 204-portal · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Feature scope](../../design/Trex-design.md#feature-decomposition)

1. Keep the host responsible for authorisation, execution and durable records. Never rely on hidden browser controls to enforce scope.
2. Keep setup state, execution outcome, severity and coverage distinct. Support missing connections and partial results.
3. Prove each wizard step independently before its navigation sequence. Preserve draft choices and prevent duplicate starts.

## Review boundary

Own the Minimal API, views, view models, shared components and browser workflows. Assessment execution, HDF conversion, aggregation and report generation remain server operations supplied through shared contracts. Record the evidence for these rules in `handoff-204.md` and the [review checklist](checklist.md). If an upstream contract changes, reopen the tests that rely on it.
