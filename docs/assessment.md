# Trex assessments: inventory, runs and evidence

An assessment starts from the saved configuration (see `docs/foundation.md`). The host builds
an inventory from approved sources, selects a plan, and runs each area's evaluator. A run is
owned by the host: closing a client never stops it, and a returning client sees the same run.

## Use

```bash
trex config save --from my-settings.json
trex assess run --acknowledge-authorisation      # waits for the terminal state
trex assess status --run <assessment-id>         # add --output json for the document
trex assess cancel --run <assessment-id>         # cancellation is propagated to the run
```

`assess run` without `--acknowledge-authorisation` refuses to start. Runs are stored as JSON
under `$TREX_RUNS` (default `./trex-runs`); reassessing does not disturb earlier runs.

## Inventory and plan

Observations from sources are reconciled by identity key into one component each, with the
source of every observation preserved. Conflicting observations are kept as conflicts rather
than averaged. Observations from unapproved sources remain **suggestions** and never enter the
executable plan; exclusions from the configuration apply to every source. The reconciled
inventory becomes a schema-validated HDF System document, and the plan maps baseline
requirements only to applicable, in-scope components.

## Areas and outcomes

Each area (infrastructure, web, email, cloud, identity, software, containers, resilience)
produces one of four outcomes for a component:

| Outcome | Meaning |
| --- | --- |
| Passed | Evidence was supplied and clean. |
| Failed | Evidence was supplied and shows a problem. |
| Limitation | Evidence was missing or permissions were limited. Never a pass. |
| Inconclusive | Evidence was present but could not be converted or interpreted. |

A run is `Completed` only when every group passes; otherwise it is `Failed` (or `Cancelled`),
with completed groups retained. Progress is a percentage only once the plan is built and the
total number of groups is known.

## Goat comparison

The OpenWAF path is exercised separately from the direct path on the same controlled
application instance. The comparison rests on application-side evidence (response body
markers), not HTTP status alone: a different instance or a missing path is inconclusive, and a
benign workflow blocked on the WAF path is a mismatch.

## Errors and exit codes

As for the foundation CLI: 0 success, 1 failure, 2 usage, 3 unavailable, 4 denied,
130 cancelled.

## Verify

```bash
dotnet test Trex.slnx
```
