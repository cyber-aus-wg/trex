# 204-portal · Operator portal and Minimal API

**Feature specification · 24 December 2026 · Planned**  
[Design](../../design/Trex-design.md) · [Local constitution](constitution-part.md) · [Plan](plan.md)

## Purpose and scope

An operator can set up Trex, start an assessment, follow its progress, inspect and export results, then reassess without repeating setup. The UI is a responsive Blazor WebAssembly application using MudBlazor.

Own the Minimal API, views, view models, shared components and browser workflows. Assessment execution, HDF conversion, aggregation and report generation remain server operations supplied through shared contracts.

**Entry condition.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

## Prioritised user scenarios

### US1 · Establish service and presentation boundaries (P1)

An operator can use the portal with the same saved configuration and outcomes as the CLI.

**Priority rationale.** Every screen depends on consistent authorisation and service behaviour.

**Independent test.** Start a test host with recording service implementations and exercise valid, malformed and denied requests.

1. **Given** a validated operation, **when** an authorised request arrives, **then** the shared service receives the expected data once
2. **Given** an invalid or unauthorised change, **when** the endpoint receives it, **then** the protected behaviour is never invoked

### US2 · Complete the three-step wizard (P1)

A first-time user can begin from business details and confirm the intended scope.

**Priority rationale.** This is the entry point for an unconfigured installation.

**Independent test.** Render W01, W02 and W03 independently with known state before running a first-use browser sequence.

1. **Given** a user without a website, **when** they defer optional connections and move Back and forward, **then** their current entries and choices remain available
2. **Given** a reviewed selection, **when** the operator acknowledges scope and double-clicks Start, **then** only one assessment begins

### US3 · Follow a run and open the right report (P1)

An operator can return to a running assessment, review results and download a selected historical report.

**Priority rationale.** Progress and reporting connect initial setup to corrective work.

**Independent test.** Drive an active, cancelled and partial run, then select an older report while a later result exists.

1. **Given** the browser was closed during execution, **when** the user returns, **then** the same run and partial evidence are available
2. **Given** a historical report, **when** the operator exports evidence, **then** the downloaded content belongs to that run

### US4 · Move from a finding to a fix (P1)

An operator can navigate from the overview to an asset, an action or an individual result and back.

**Priority rationale.** The portal must preserve the practical meaning of the report.

**Independent test.** Use the 203 example of 21 findings and eight affected assets, plus one incomplete coverage group.

1. **Given** one grouped update action, **when** the user opens its affected resources and evidence, **then** the individual results remain accessible
2. **Given** the dashboard has incomplete coverage, **when** the user chooses Improve coverage, **then** the infrastructure form opens with the previous choices

### US5 · Maintain and verify the assembled portal (P2)

A returning operator can adjust configuration, check tools and complete another assessment.

**Priority rationale.** This closes the loop once the primary pages work.

**Independent test.** Change and discard a setting, save a different change and reopen the application. Repeat the complete workflow on the assembled image.

1. **Given** unsaved changes, **when** the user discards edits, **then** the stored configuration remains unchanged
2. **Given** a verified installation, **when** the user saves settings and reassesses, **then** the earlier report remains available

## Functional requirements

| ID | Story | Required behaviour | Design checks |
| --- | --- | --- | --- |
| 204-R01 | US1 | Compose the API and typed client, establish tested shared presentation state, then implement reusable controls and responsive navigation. | T15 T18 |
| 204-R02 | US2 | Deliver W01–W03 and D01–D04, retained draft state, editing, authorisation acknowledgement and a single start operation. | T15 T16 T18 |
| 204-R03 | US3 | Deliver O01, P05, P04, D05, D06 and D07 with group activity, cancellation, report tabs, evidence, history and downloads. | T11 T15 T17 T18 |
| 204-R04 | US4 | Deliver P02, P03, P06, P07 and finally P01 using the same run-specific projections and navigation described in the catalogue. | T15 T17 T18 |
| 204-R05 | US5 | Deliver P08, shared forms, tool diagnostics, help and end-to-end responsive verification. Supply the final published client and API for integrated release. | T15 T17 T18 T19 |

### Applicable design requirements

Only the responsibilities assigned above belong to this feature. Shared requirements are verified again at integration.

| Source | Requirement |
| --- | --- |
| C05 | Keep the application accessible to a user without a detailed inventory. Defer optional connections and technical settings. |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |
| FR01 | Open the setup wizard on first use. Return a configured user to the security overview. |
| FR02 | Collect the organisation name, business email and website. Accept a website with or without a scheme. Support an organisation without a website. |
| FR03 | Derive the email and website domains. Suggest a website from the business email domain, allow corrections and preserve entries on Back. |
| FR04 | Present known and suggested services as cards. Explain the source of a suggestion in plain language. Let the user review, connect, add information, add another service or defer optional configuration. |
| FR05 | Let the operator select a provider account and applicable resources, review required access and choose whether to include the service. |
| FR06 | Show organisation details, included and unconfigured services, scope, exclusions and warnings before starting. Allow edits and require the authorisation acknowledgement. Prevent duplicate submissions. |
| FR07 | Save organisation and infrastructure configuration for reuse. Settings must reuse the setup forms. |
| FR08 | Establish an inventory from the information available for the selected environment. Support internal inventory discovery without requiring the operator to enter every device and accept existing inventory reports. |
| FR09 | Reconcile repeated observations of a resource. Retain the source and confidence of identification. Distinguish an observed service from an inferred product or version. |
| FR10 | Show installed tools, versions, readiness, configuration needs and enablement. Allow individual configuration and a check of the whole toolchain. |
| FR11 | Select applicable tools and baselines for the approved components. Show missing configuration or unavailable tools and how they affect coverage. |
| FR12 | Run the assessment on the host. Track group and tool status, elapsed time, available results and errors. Allow the browser to close and later reconnect to the same run. |
| FR13 | Allow the operator to cancel an active run after confirmation. Retain completed results and identify the run as cancelled. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. |
| FR16 | Present the latest assessment time and state, finding counts by severity, priority actions, coverage and access to the report. Show an active run when present. |
| FR17 | Support inventory search, type and severity filters, paging and selection of an asset. Show its relevant properties, services, findings and evidence. |
| FR18 | Show assessment history with status, dates, counts and access to each report. Preserve the relationship between the selected run and its results. |
| FR19 | Provide a consolidated report with Summary, Findings, Coverage and Technical views. Show expected coverage alongside actual execution. |
| FR20 | Group findings by corrective action. Keep action, finding and distinct affected-asset counts separate. Allow severity and category filtering, search and access to the individual findings. |
| FR21 | Explain why each action matters, list corrective steps and affected assets, and link to supporting evidence, controls and references. |
| FR22 | Offer report download and remediation export. Present only applicable formats from PDF, HTML, CSV and HDF JSON. Allow supporting evidence to be included where applicable. |
| FR23 | Reassess using the saved configuration without repeating setup. Compare assessments and distinguish a verified fix from a result that is simply absent on the later run. |
| FR24 | Provide help and access to documentation from the setup and application layouts. Keep tool diagnostics and raw HDF available on demand. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT03 | The server owns configuration, tool execution, progress and results. The Blazor WebAssembly client presents state and requests operations. Closing a browser must not end a running assessment. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT05 | Report the availability, version and configuration of each tool. Distinguish a disabled tool, a missing dependency, a missing connection and an execution failure. |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. |
| RT07 | Make website, business email, internal infrastructure, provider and recovery coverage depend on available evidence. A container's location alone cannot establish complete coverage. |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. |

## Data and relationships

Translate the shared configuration, execution and report contracts into the view models listed below. Keep draft input, UI selection and validation in the presentation layer. Revalidate every submitted operation on the server. Providers and raw credentials remain outside browser state.

## Edge cases

- No website, a wrong suggestion, an unavailable provider or a deferred connection must not create a false Ready state.
- A second click while starting must not enqueue another run. A cancelled dialog must not apply its pending operation.
- When progress cannot be measured show the known state and elapsed time. Reconnection must locate the same run.
- Empty inventory, a cancelled assessment, unavailable evidence and no prior results must be distinguishable from a clean assessment.

## Page sequence and components

1. Start the Docker image and open Trex.
2. Enter organisation details in **W01**. Review suggested and known services in **W02**. Connect accounts or leave optional services for later.
3. Review scope in **W03**. Edit earlier steps without losing subsequent selections. Acknowledge authority and start once.
4. Follow **O01** or leave the page while the assessment continues. Expand technical details only when needed.
5. Open **P01** for completed or partial results. If execution failed, inspect the errors and return to the relevant configuration. A cancelled run remains identifiable in history.

### Returning operator

| User intent | Page sequence | Expected result |
| --- | --- | --- |
| Repeat the assessment | P01 → Reassess → O01 → P01 | One action starts a new run using saved settings. |
| Resolve the highest priority issue | P01 → P07 → P03 or D05 | The operator sees corrective steps, affected assets and evidence. |
| Review a severity | P01 severity card → P05 Findings | The list reflects the selected assessment and severity. |
| Investigate an asset | P02 → P03 → P07 | The operator can follow a finding to the grouped corrective action. |
| Review history | P04 → P05 → D05 or D06 | Evidence and exports refer to the selected historical run. |
| Improve coverage | P01 → W02 infrastructure form → review | Missing connections can be supplied without re-entering organisation details. |
| Maintain the toolchain | P08 Tools → Check all tools → diagnostics | The operator can distinguish ready, disabled and misconfigured tools. |
| Verify a change | P07 → Reassess → O01 → P05 | The later assessment can be compared with the earlier evidence. |

### Page catalogue

The application drawer contains Overview, Inventory, Assessments, Remediation and Settings. Help is available separately. Detail pages retain their parent navigation context.

| ID | Page and route | View model | Main controls and content |
| --- | --- | --- | --- |
| W01 | Your organisation · `/setup/organisation` | `OrganisationViewModel` | Organisation, email, website, no-website option, inline validation, Continue. |
| W02 | Your infrastructure · `/setup/infrastructure` | `InfrastructureViewModel` | Service cards, Add another service, Back, Skip for now, Continue. |
| W03 | Review and start · `/setup/review` | `ReviewViewModel` | Editable summaries, assessment options, acknowledgement, Start assessment. |
| O01 | Assessment progress · `/assessments/{id}/progress` | `AssessmentProgressViewModel` | Progress, elapsed time, group activity, expandable tool details, cancel and available results. |
| P01 | Security overview · `/` | `OverviewViewModel` | Latest run, four severity cards, priority actions, coverage, download, export and reassess. |
| P02 | Inventory · `/inventory` | `InventoryViewModel` | Asset counts, search, filters, paged rows and export. |
| P03 | Asset details · `/inventory/{id}` | `AssetViewModel` | Type-specific information, Findings, Services and Evidence tabs. |
| P04 | Assessments · `/assessments` | `AssessmentsViewModel` | Latest assessment, active run, history, new assessment and download. |
| P05 | Assessment report · `/assessments/{id}` | `AssessmentViewModel` | Summary, Findings, Coverage, Technical, download and remediation links. |
| P06 | Remediation · `/remediation` | `RemediationViewModel` | Grouped actions, counts, filters, search and export. |
| P07 | Remediation details · `/remediation/{id}` | `RemediationDetailViewModel` | Explanation, steps, assets, evidence, controls, references, export and reassess. |
| P08 | Settings · `/settings` | `SettingsViewModel` | Organisation, Infrastructure, Tools and System tabs, Save changes and Discard. |

### Reusable dialogs

| ID | Dialog and view model | Data and purpose |
| --- | --- | --- |
| D01 | Add a service · `ServiceSelectionViewModel` | Search available services by name or browse the cloud, business application and infrastructure groups. |
| D02 | Configure a service · `ServiceConfigurationViewModel` | Edit the connection name, account, applicable subscription, inclusion and advanced settings. |
| D03 | Connect an account · `ConnectionViewModel` | Explain the provider and permissions, offer provider sign-in or cancel. |
| D04 | Assessment scope · `ScopeViewModel` | Review selected resources and exclusions, then apply or cancel. |
| D05 | Evidence details · `EvidenceViewModel` | Show result, severity, asset, assessment, source, control, description, technical evidence, HDF and references. |
| D06 | Export · `ExportViewModel` | Select content, applicable format and whether to include evidence. |
| D07 | Confirmation · `ConfirmationViewModel` | Explain the effect of a pending action and let the operator proceed or return. |

### Presentation requirements

Use one application bar with Trex and CyberAus branding, the current organisation and its profile indicator. Use a wizard layout with a step timeline and a main layout with the navigation drawer. Use shared MudBlazor components for cards, status indicators, lists, coverage, progress, forms, dialogs and empty states.

| Service card state | Meaning | Action |
| --- | --- | --- |
| Ready | Sufficient information is available for the selected service. | Review |
| Suggested | The provider is likely and requires confirmation. | Connect |
| Optional | The operator can add this integration for more coverage. | Connect |
| Unknown | Insufficient information is available. | Add information |

These are **setup states**. A ready connection says nothing about whether an assessment has passed. The dashboard shows Critical, High, Medium and Low counts separately from coverage. A coverage indicator such as **3 of 5** means three assessment groups have complete coverage. Show the remaining groups and their individual states.

| Element | Desktop | Tablet | Mobile |
| --- | --- | --- | --- |
| Drawer | Persistent | Collapsible | Temporary |
| Wizard progress | Vertical timeline | Vertical timeline | Compact step indicator |
| Infrastructure cards | Two columns | Two columns | One column |
| Severity cards | Four columns | Two columns | Two columns |
| Priority actions and coverage | Eight and four grid columns | Stacked | Stacked |
| Page actions | Right aligned | Right aligned | Full width |
| Wizard navigation | Bottom row | Bottom row | Sticky bottom row |

## View-model contracts

[Named properties and types](../../design/Trex-design.md#view-models-and-data-properties) · [Shared presentation classes](../../design/Trex-design.md#other-shared-presentation-classes)

Use the 163 named properties as specified on the 18 detailed view models. Preserve string UI identifiers, nullable data, collection meaning and distinction between primary and derived fields. Use the other shared and dialog classes for the purposes in the design. Keep display state separate from HDF.

## Success criteria

- **SC01 · US1** — Tests prove validation and authorisation before side effects. Shared view models and controls render empty, ready, limited and error states.
- **SC02 · US2** — All three pages pass in isolation and as a sequence, including edits and deferred services, with one recorded start.
- **SC03 · US3** — Reconnecting creates no duplicate run. Both confirmation paths work. Every report tab and export retains its selected assessment.
- **SC04 · US4** — Inventory, remediation and dashboard counts agree. Severity links retain their filters and all 21 findings remain accessible without duplicate asset rows.
- **SC05 · US5** — All twelve routes and seven dialogs have browser evidence across the specified layouts. T19 is verified against the combined candidate at integrated release.

## Assumptions and decisions

NEEDS CLARIFICATION — use verified host authorisation settings and provider permissions. API route names beyond the specified browser routes, provider-specific inputs and exact responsive breakpoints remain implementation details. Use the agreed service interfaces and observable layout requirements.
