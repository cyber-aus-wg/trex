# 201-toolchain · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Feature scope](../../design/Trex-design.md#feature-decomposition)

1. Account for the complete selected set. A version check, a missing provider, a mock or a passing negative test cannot qualify an integration.
2. Keep import-only support distinct from included third-party software. Retain licence, version and format evidence.
3. Accept interoperability only after a real exchange. Retain the source when a parser or converter fails.

## Review boundary

This feature owns distribution, tool readiness, common execution, conversion and the acceptance gate. Assessment policy, detailed category workflows and the end-user report remain downstream. Record the evidence for these rules in `handoff-201.md` and the [review checklist](checklist.md). If an upstream contract changes, reopen the tests that rely on it.
