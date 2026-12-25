# 204-portal · Handoff

## Scope and owner

- **Feature**: 204-portal · **Owner**: Maryanne Lynch · **Started**: 2026-12-25
- **Source revision**: `4626265` (201 complete; 203 complete; 202 awaiting only this feature's
  browser half of T11) · **Candidate**: none yet

## Settled decisions

- **Naming**: `src/CyberAus.Trex.Api/`, `src/CyberAus.Trex.Web/`, `tests/CyberAus.Trex.Api.Tests/`,
  `tests/CyberAus.Trex.Web.Tests/`, `tests/CyberAus.Trex.Browser.Tests/`, all under the
  `CyberAus.Trex` namespace prefix. Deviation from the plan's `Trex.Api`/`Trex.Web` paths recorded here.
- **MudBlazor 9.17.0** (targets net10.0). View models are plain C# classes tested with xUnit;
  pages are thin Blazor shells. Component rendering is verified with Playwright Chromium
  (bUnit not adopted — view-model + browser coverage is the evidence path).
- **API**: thin Minimal API adapters over the shared services (`ConfigurationService`,
  `AssessmentService`, `AssessmentCoordinator`, reporting projections and `ReportGenerator`).
  The local operator is the caller, as in the CLI; configured claims are honoured through the
  shared access policy. The host serves the published Blazor client from `wwwroot`.
- **Draft state**: wizard drafts live in the client (`WizardState`); every submission is
  revalidated by the server. A second Start while one is in flight is prevented client-side
  and deduplicated server-side by the coordinator's fingerprint guard.

## Changes and evidence

_To be filled at each verified checkpoint._

## Outstanding work

- All phases. Baseline recorded at T002.

## Resume

**Next**: T002 — establish the API, Web and test projects.
