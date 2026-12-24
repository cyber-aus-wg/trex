# 200-foundation · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Feature scope](../../design/Trex-design.md#feature-decomposition)

1. Keep HDF wire names, optionality, native identifiers and document relationships schema-derived. Generated code must be reproducible.
2. Keep durable settings and original assessment records independent of transient display and process state.
3. The CLI and later API must use shared service contracts. Domain behaviour cannot live in a parser.

## Review boundary

This feature establishes contracts and the CLI composition root. Tool binaries and self-test belong to 201, assessment decisions to 202, report production to 203 and the web host to 204. Record the evidence for these rules in `handoff-200.md` and the [review checklist](checklist.md). If an upstream contract changes, reopen the tests that rely on it.
