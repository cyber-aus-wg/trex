# Trex reporting: projections, actions, comparisons and exports

Reporting consumes validated HDF documents (baseline, system, plan and results) for a selected
run. Every total is traceable to a component, requirement, run and source. The portal renders
these projections; nothing about reporting policy lives in the browser.

## Projections

- **Summary** — failed and passed results counted separately, plus failed results by severity.
  An unevaluated requirement contributes to neither count.
- **Coverage** — expected coverage comes from the plan; actual coverage from the results.
  `Complete`, `Partial` or `None` (unknown). Unknown is never presented as passed.
- **Findings** — failed results with component, severity, description and source evidence,
  filterable by severity, category and search text, with paging.
- **Corrective actions** — findings grouped by the corrective guidance recorded on their
  baseline requirement. Action, finding and distinct-asset counts are always separate, and a
  shared asset appears under each of its actions. Guidance that was never recorded is flagged
  as missing, not invented; an action with no recorded commitment remains a recommendation.

## Comparisons

Comparing two runs classifies each (requirement, resource) pair as `fixed`, `regressed`,
`new`, `absent`, `updated` or `unchanged`. A requirement absent from the later run is
**absent**, never fixed — missing coverage cannot establish a fix. The comparison emits a
validated HDF Comparison document and one validated change event per changed pair. A single
run needs no comparison.

## Exports

All exports come from the selected run and agree with each other:

| Format | Content | Evidence inclusion |
| --- | --- | --- |
| HDF JSON | The validated results document (source of truth) | Accepted (evidence travels in the document) |
| HTML | Summary, coverage, actions and findings | Supported |
| CSV | Findings rows | Supported (evidence column) |
| PDF | Summary and findings (presentation only) | Not supported — refused, not silently dropped |
| Remediation CSV | One row per corrective action | Not supported — refused |

An unknown run is rejected. Heimdall exchange uses a legacy `profiles/controls` export
converter, because Heimdall Lite 2.15.0 does not recognise HDF 3.9.0 documents; the HDF 3.9.0
export remains authoritative.

## Verify

```bash
dotnet test Trex.slnx
```
