# Trex design document

**CyberAus Working Group · MIT licence**

Trex gives an organisation one way to assess its infrastructure and one report that explains what to fix. An operator can begin with a business email address and website, add the services they know about, and improve coverage over time. The report shows which assets are affected, what evidence supports each recommendation and what remains unassessed.

**Contents**

1. [Problem Statement](#problem-statement)
2. [Solution Statement](#solution-statement)
3. [Intent](#intent)
4. [Goals](#goals)
5. [Scope](#scope)
6. [Constraints](#constraints)
7. [Functional Requirements](#functional-requirements)
8. [Workflows and Page Sequence](#workflows-and-page-sequence)
9. [Object Model](#object-model)
10. [Runtime Requirements](#runtime-requirements)
11. [Feature Decomposition](#feature-decomposition)
12. [Test Requirements](#test-requirements)

## Problem Statement

An organisation may know its business email address and website without knowing who hosts its services, which devices are on its network or which cloud resources it uses. Requiring a complete inventory before the first assessment places the hardest part of the job at the beginning.

Existing open-source tools each answer part of the question. They accept different inputs, produce different reports and may describe the same issue on multiple assets. Someone must configure the tools, interpret their results, reconcile overlapping evidence and decide what to patch or secure first. A missing result can be particularly misleading when a tool failed or a provider was never connected.

The operator needs to answer four questions.

1. What do we have?
2. What did we actually assess?
3. What should we fix first, and where?
4. Did the changes resolve the problem?

## Solution Statement

Distribute Trex as a single Docker image with a command-line interface and a responsive web portal. Trex coordinates existing free and open-source tools, retains their native reports and represents assessment data directly in MITRE's Heimdall Data Format (HDF). One assessment can draw on several tools.

The portal guides the operator through organisation details, infrastructure and scope review. It presents the resulting evidence as an inventory, a prioritised list of corrective actions and one consolidated report. The operator can open an individual result, export work for others and repeat the assessment using the saved configuration.

For example, 21 update findings across eight devices can become one action, **Install security updates**, with links to all eight devices and all 21 findings. The user sees one job to organise. The report retains the evidence behind it.

## Intent

Trex began as the counterpart to Goat for testing OpenWAF. Its broader purpose is to make an infrastructure audit practical for people who may have little knowledge of the environment they manage. OpenWAF remains one assessment case within that wider purpose.

Use existing tools wherever possible. Trex owns the work of running them together, translating unsupported outputs, relating results to assets and explaining what needs attention. Keep technical information available to reviewers while letting an operator complete familiar tasks without knowing the names or command lines of the underlying tools.

Prove the entire toolchain in the distributed image before developing individual assessment types. A working end-to-end path from each tool to validated evidence is the first major delivery milestone.

## Goals

| Goal | Observable outcome |
| --- | --- |
| Lower the effort of a first assessment | A user can start with business details, review suggestions and proceed without supplying a complete inventory. |
| Make coverage visible | The report distinguishes what was checked, what was only partly assessed and what remains unknown or outside scope. |
| Combine multiple tools | One run produces one report with the contributing tools and their evidence available for inspection. |
| Give the user a practical order of work | Priority actions explain why they matter, what to do and which resources are affected. |
| Support repeat assessment | The operator can reuse settings, inspect previous reports and compare evidence after changes. |
| Preserve interoperability | Trex can validate, exchange and compare HDF data without maintaining a second assessment schema. |
| Keep delivery simple | The user can install one image, check the toolchain and enable or configure the tools they need. |

## Scope

### Included

| Area | Coverage |
| --- | --- |
| Organisation and inventory | Business details, suggested providers, service configuration, reviewed inventory and imported inventory data. |
| On-premises infrastructure | Devices and services on authorised internal networks, including environments without an existing inventory. |
| Web and email | Website, transport security, business email and associated configuration. |
| Cloud and identity | Connected providers, cloud resources and identity configuration. The setup examples include Microsoft 365 and Azure. |
| Software and containers | Software, dependencies, container images, configuration and supporting software supply-chain evidence. |
| Resilience | Backup and recovery evidence where available. |
| WAF assessment | Compare expected application behaviour through OpenWAF and directly against the same Goat application in the test environment. |
| Evaluation and reporting | HDF baselines, results, evidence, remediation, comparisons, report downloads and Heimdall compatibility. |
| Operation | Docker distribution, CLI, tool configuration, self-test, progress, cancellation, history, settings and help. |

### Outside this design

- Exploit execution and development of a new scanning or service-fingerprinting engine.
- Applying patches or changing assessed systems automatically. The operator uses the recommendations and reassesses after changes.
- A separate Trex assessment data standard, a parallel asset model or an overall security score.
- Separate products or separately numbered features for every provider, tool or assessment category.

## Constraints

| ID | Constraint |
| --- | --- |
| C01 | Trex is a free, open-source CyberAus project under the MIT licence. Third-party software and data retain their own terms. Include only redistributable components in the image. |
| C02 | Provide one Docker image. Make tools available in the image or easy to install or enable where applicable. Make their availability visible. |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. |
| C04 | Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats. |
| C05 | Keep the application accessible to a user without a detailed inventory. Defer optional connections and technical settings. |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |

## Functional Requirements

### Set up and review the environment

| ID | Requirement |
| --- | --- |
| FR01 | Open the setup wizard on first use. Return a configured user to the security overview. |
| FR02 | Collect the organisation name, business email and website. Accept a website with or without a scheme. Support an organisation without a website. |
| FR03 | Derive the email and website domains. Suggest a website from the business email domain, allow corrections and preserve entries on Back. |
| FR04 | Present known and suggested services as cards. Explain the source of a suggestion in plain language. Let the user review, connect, add information, add another service or defer optional configuration. |
| FR05 | Let the operator select a provider account and applicable resources, review required access and choose whether to include the service. |
| FR06 | Show organisation details, included and unconfigured services, scope, exclusions and warnings before starting. Allow edits and require the authorisation acknowledgement. Prevent duplicate submissions. |
| FR07 | Save organisation and infrastructure configuration for reuse. Settings must reuse the setup forms. |

### Establish inventory and run the assessment

| ID | Requirement |
| --- | --- |
| FR08 | Establish an inventory from the information available for the selected environment. Support internal inventory discovery without requiring the operator to enter every device and accept existing inventory reports. |
| FR09 | Reconcile repeated observations of a resource. Retain the source and confidence of identification. Distinguish an observed service from an inferred product or version. |
| FR10 | Show installed tools, versions, readiness, configuration needs and enablement. Allow individual configuration and a check of the whole toolchain. |
| FR11 | Select applicable tools and baselines for the approved components. Show missing configuration or unavailable tools and how they affect coverage. |
| FR12 | Run the assessment on the host. Track group and tool status, elapsed time, available results and errors. Allow the browser to close and later reconnect to the same run. |
| FR13 | Allow the operator to cancel an active run after confirmation. Retain completed results and identify the run as cancelled. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. |

### Understand, act and reassess

| ID | Requirement |
| --- | --- |
| FR16 | Present the latest assessment time and state, finding counts by severity, priority actions, coverage and access to the report. Show an active run when present. |
| FR17 | Support inventory search, type and severity filters, paging and selection of an asset. Show its relevant properties, services, findings and evidence. |
| FR18 | Show assessment history with status, dates, counts and access to each report. Preserve the relationship between the selected run and its results. |
| FR19 | Provide a consolidated report with Summary, Findings, Coverage and Technical views. Show expected coverage alongside actual execution. |
| FR20 | Group findings by corrective action. Keep action, finding and distinct affected-asset counts separate. Allow severity and category filtering, search and access to the individual findings. |
| FR21 | Explain why each action matters, list corrective steps and affected assets, and link to supporting evidence, controls and references. |
| FR22 | Offer report download and remediation export. Present only applicable formats from PDF, HTML, CSV and HDF JSON. Allow supporting evidence to be included where applicable. |
| FR23 | Reassess using the saved configuration without repeating setup. Compare assessments and distinguish a verified fix from a result that is simply absent on the later run. |
| FR24 | Provide help and access to documentation from the setup and application layouts. Keep tool diagnostics and raw HDF available on demand. |

## Workflows and Page Sequence

### First assessment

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

## Object Model

### HDF assessment data

The [MITRE HDF schemas](https://github.com/mitre/hdf-libs#schema-types) define assessment data. Use the eight HDF document types discussed for HDF 3.9. Generate the C# classes from the corresponding schemas. The schema defines property names, data types, cardinality and required values. The table identifies the data each class carries and its purpose in Trex.

| Class | HDF data | Purpose in Trex |
| --- | --- | --- |
| `HdfSystem` | System boundary, components and their relationships | Represent the environment and the resources shown in Inventory. |
| `HdfBaseline` | Requirements, severity, checks, corrective guidance and framework references | Describe what should be assessed, including the Australian requirements expressed as baselines. |
| `HdfPlan` | Applicable baselines and system components | Represent which requirements apply to which parts of the reviewed environment. |
| `HdfResults` | Evaluated requirements, individual results, target information and timing | Retain outcomes and supporting observations for the assessment. |
| `HdfAmendments` | Attestations, waivers, plans of action and milestones | Represent applicable amendments and recorded remediation commitments. |
| `HdfEvidencePackage` | References to related assessment documents | Relate the system, baselines, plan, results and applicable amendments for review. |
| `HdfComparison` | Differences between comparable HDF documents | Present changes in systems, baselines or assessment results. |
| `HdfRequirementChangeEvent` | Individual requirement changes across results | Distinguish new, absent, updated, fixed and regressed requirements. |

The eight types describe the supported model. An initial assessment does not need an earlier run, a comparison or a remediation commitment to produce a report.

| User-facing concept | Representation | Relationship |
| --- | --- | --- |
| Asset | HDF component | Inventory and asset details present the same component. |
| Assessment | Plan and results, with Trex execution state | A plan identifies intended coverage. Results establish what was evaluated. |
| Observation | Requirement result and evidence | A tool supplies evidence for a particular evaluation. |
| Finding | Evaluated requirement and relevant results | The UI can show a finding in a report, against an asset and under a corrective action. |
| Recommended action | Corrective guidance grouped across affected results | One recommendation can refer to multiple findings and components. |
| Recorded remediation task | Plan of action and milestones in amendments, when present | A recommendation alone does not establish that work has been undertaken. |
| Coverage | Intended scope compared with execution and available results | Incomplete evidence remains visible even if no failures were reported. |
| Report | A presentation of the assessment and its evidence | Summary, technical results and exports refer to the same run. |

### Trex operational classes

Trex owns execution and configuration. These classes support the HDF lifecycle without redefining its assessment entities. The design identifies their responsibilities without prescribing additional property names.

| Class | Data or collaborators | Purpose |
| --- | --- | --- |
| `Configuration` | Organisation, services, selected scope and tool configuration | Retain the settings needed to repeat an assessment. |
| `ToolConfiguration` | Selected tool, enablement and applicable settings | Describe how a tool is configured for use. |
| `ToolExecution` | Tool, state, timing, output and errors | Track a particular execution and its evidence. |
| `ToolChain` | Configured tools, dependencies and execution order | Coordinate tool availability, self-test and execution. |
| `AssessmentCoordinator` | Configuration, plan, toolchain and results | Manage the assessment lifecycle, including progress and cancellation. |
| `ToolRunner` | Tool configuration and execution | Run a tool and collect its output and execution outcome. |
| `ReportGenerator` | HDF documents, coverage and remediation projections | Produce the consolidated report and requested exports. |

### View models and data properties

View models project assessment data or hold user-interface state. Their identifiers, selected tabs, filters and validation flags are local to that purpose. They do not change the HDF schema. A question mark indicates a nullable value. A collection without a specified element type retains that level of detail.

#### Wizard

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `OrganisationViewModel` | `OrganisationName` | `string` | Organisation display name. |
| `OrganisationViewModel` | `BusinessEmail` | `string` | Business email used to derive the email domain. |
| `OrganisationViewModel` | `Website` | `string?` | Website entered or accepted by the operator. |
| `OrganisationViewModel` | `HasWebsite` | `bool` | Whether the website field applies. |
| `OrganisationViewModel` | `EmailDomain` | `string` | Domain derived from the business email address. |
| `OrganisationViewModel` | `WebsiteDomain` | `string?` | Domain derived from the website when supplied. |
| `OrganisationViewModel` | `IsValid` | `bool` | Whether the form can proceed. |
| `OrganisationViewModel` | `IsBusy` | `bool` | Whether organisation details are being processed. |
| `OrganisationViewModel` | `ValidationErrors` | `Collection` | Field-level feedback. |
| `InfrastructureViewModel` | `OrganisationName` | `string` | Organisation whose services are shown. |
| `InfrastructureViewModel` | `Services` | `ServiceCardViewModel[]` | Cards for known, suggested and optional services. |
| `InfrastructureViewModel` | `ReadyCount` | `int` | Number of services ready to assess. |
| `InfrastructureViewModel` | `SuggestedCount` | `int` | Number of suggested integrations. |
| `InfrastructureViewModel` | `UnknownCount` | `int` | Number of services lacking information. |
| `InfrastructureViewModel` | `IsBusy` | `bool` | Whether infrastructure information is being processed. |
| `InfrastructureViewModel` | `CanContinue` | `bool` | Whether forward navigation is available. |
| `ServiceCardViewModel` | `Id` | `string` | Identifier of the displayed service. |
| `ServiceCardViewModel` | `Name` | `string` | Service display name. |
| `ServiceCardViewModel` | `Description` | `string` | Supporting information or reason for a suggestion. |
| `ServiceCardViewModel` | `Icon` | `string` | Visual identifier for the service. |
| `ServiceCardViewModel` | `Status` | `ServiceStatus` | Setup state displayed on the card. |
| `ServiceCardViewModel` | `ActionText` | `string` | Label for the contextual action. |
| `ServiceCardViewModel` | `IsEnabled` | `bool` | Whether the service is included in the assessment. |
| `ServiceCardViewModel` | `IsConnected` | `bool` | Whether a provider connection is available. |
| `ServiceCardViewModel` | `StatusMessage` | `string?` | Additional information about the current state. |
| `ReviewViewModel` | `Organisation` | `OrganisationViewModel` | Organisation details for review. |
| `ReviewViewModel` | `Services` | `ServiceCardViewModel[]` | Services and their inclusion states. |
| `ReviewViewModel` | `Scope` | `ScopeViewModel` | Reviewed boundaries and exclusions. |
| `ReviewViewModel` | `IncludedCount` | `int` | Number of included services. |
| `ReviewViewModel` | `ExcludedCount` | `int` | Number of excluded services. |
| `ReviewViewModel` | `Warnings` | `Collection` | Configuration issues to show before starting. |
| `ReviewViewModel` | `IsAuthorised` | `bool` | Operator acknowledgement for the selected resources. |
| `ReviewViewModel` | `CanStart` | `bool` | Whether the configured assessment may start. |
| `ReviewViewModel` | `IsStarting` | `bool` | Whether a start request is already in progress. |

#### Progress and overview

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `AssessmentProgressViewModel` | `AssessmentId` | `string` | Run being monitored. |
| `AssessmentProgressViewModel` | `OrganisationName` | `string` | Organisation being assessed. |
| `AssessmentProgressViewModel` | `Status` | `AssessmentStatus` | Overall execution state. |
| `AssessmentProgressViewModel` | `StartedAt` | `DateTimeOffset` | Start of the run. |
| `AssessmentProgressViewModel` | `Elapsed` | `TimeSpan` | Time spent running. |
| `AssessmentProgressViewModel` | `Progress` | `double?` | Completion percentage when measurable. |
| `AssessmentProgressViewModel` | `Groups` | `AssessmentGroupViewModel[]` | Individual assessment groups and their activity. |
| `AssessmentProgressViewModel` | `CompletedCount` | `int` | Number of completed groups. |
| `AssessmentProgressViewModel` | `TotalCount` | `int` | Number of groups planned for this run. |
| `AssessmentProgressViewModel` | `Errors` | `Collection` | Errors encountered during execution. |
| `AssessmentProgressViewModel` | `CanCancel` | `bool` | Whether cancellation is available. |
| `AssessmentProgressViewModel` | `HasResults` | `bool` | Whether any results can be viewed. |
| `AssessmentGroupViewModel` | `Name` | `string` | Group label in assessment activity. |
| `AssessmentGroupViewModel` | `Status` | `ExecutionStatus` | Execution state of this group. |
| `AssessmentGroupViewModel` | `StartedAt` | `DateTimeOffset?` | Time the group began, if started. |
| `AssessmentGroupViewModel` | `CompletedAt` | `DateTimeOffset?` | Time the group finished, if completed. |
| `AssessmentGroupViewModel` | `Progress` | `double?` | Group completion when measurable. |
| `AssessmentGroupViewModel` | `Tools` | `ToolExecutionViewModel[]` | Individual executions shown in technical details. |
| `AssessmentGroupViewModel` | `Message` | `string?` | Explanation of the current state or problem. |
| `OverviewViewModel` | `OrganisationName` | `string` | Organisation shown in the dashboard. |
| `OverviewViewModel` | `LastAssessmentId` | `string?` | Latest assessment available for navigation. |
| `OverviewViewModel` | `LastAssessmentAt` | `DateTimeOffset?` | Time of the latest assessment. |
| `OverviewViewModel` | `AssessmentStatus` | `AssessmentStatus` | State of the displayed assessment. |
| `OverviewViewModel` | `SeveritySummary` | `SeveritySummaryViewModel` | Finding counts by severity. |
| `OverviewViewModel` | `PriorityActions` | `RemediationItemViewModel[]` | Highest priority corrective actions. |
| `OverviewViewModel` | `Coverage` | `CoverageViewModel` | Coverage by assessment area. |
| `OverviewViewModel` | `HasActiveAssessment` | `bool` | Whether an assessment is currently running. |
| `OverviewViewModel` | `CanDownload` | `bool` | Whether the report is available. |

#### Inventory

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `InventoryViewModel` | `Assets` | `AssetSummaryViewModel[]` | Asset rows for the current page. |
| `InventoryViewModel` | `Summary` | `InventorySummaryViewModel` | Inventory totals and categories. |
| `InventoryViewModel` | `SearchText` | `string?` | Current inventory search. |
| `InventoryViewModel` | `SelectedType` | `string?` | Asset type filter. |
| `InventoryViewModel` | `SelectedSeverity` | `Severity?` | Severity filter. |
| `InventoryViewModel` | `SelectedAssessmentId` | `string?` | Assessment supplying the inventory. |
| `InventoryViewModel` | `PageNumber` | `int` | Current page. |
| `InventoryViewModel` | `PageSize` | `int` | Rows per page. |
| `InventoryViewModel` | `TotalCount` | `int` | Total matching assets across pages. |
| `InventoryViewModel` | `IsLoading` | `bool` | Whether the inventory is being loaded. |
| `AssetSummaryViewModel` | `Id` | `string` | Asset identifier for navigation. |
| `AssetSummaryViewModel` | `Name` | `string` | Asset display name. |
| `AssetSummaryViewModel` | `Type` | `string` | Asset category. |
| `AssetSummaryViewModel` | `Description` | `string?` | Additional identifying information. |
| `AssetSummaryViewModel` | `FindingCount` | `int` | Number of related findings. |
| `AssetSummaryViewModel` | `HighestSeverity` | `Severity?` | Highest severity among related findings, when available. |
| `AssetSummaryViewModel` | `CoverageStatus` | `CoverageStatus` | Extent to which the asset was assessed. |
| `AssetSummaryViewModel` | `LastAssessedAt` | `DateTimeOffset?` | Most recent assessment time for the asset. |
| `AssetViewModel` | `Id` | `string` | Selected asset identifier. |
| `AssetViewModel` | `Name` | `string` | Asset display name. |
| `AssetViewModel` | `Type` | `string` | Asset category determining relevant details. |
| `AssetViewModel` | `Platform` | `string?` | Known platform. |
| `AssetViewModel` | `Environment` | `string?` | Environment associated with the resource. |
| `AssetViewModel` | `Properties` | `PropertyViewModel[]` | Type-specific display names and values. |
| `AssetViewModel` | `Services` | `ServiceSummaryViewModel[]` | Services associated with this asset. |
| `AssetViewModel` | `Findings` | `FindingViewModel[]` | Findings affecting the asset. |
| `AssetViewModel` | `Evidence` | `EvidenceViewModel[]` | Evidence supporting the displayed results. |
| `AssetViewModel` | `LastAssessedAt` | `DateTimeOffset?` | Most recent assessment time. |
| `AssetViewModel` | `SelectedTab` | `int` | Current details tab. |

#### Assessment history and reports

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `AssessmentsViewModel` | `LatestAssessment` | `AssessmentSummaryViewModel?` | Most recent assessment summary, if available. |
| `AssessmentsViewModel` | `ActiveAssessment` | `AssessmentSummaryViewModel?` | Running assessment available for monitoring. |
| `AssessmentsViewModel` | `Assessments` | `AssessmentSummaryViewModel[]` | History rows for the current page. |
| `AssessmentsViewModel` | `SelectedStatus` | `AssessmentStatus?` | History status filter. |
| `AssessmentsViewModel` | `PageNumber` | `int` | Current history page. |
| `AssessmentsViewModel` | `PageSize` | `int` | History rows per page. |
| `AssessmentsViewModel` | `TotalCount` | `int` | Total matching assessments. |
| `AssessmentSummaryViewModel` | `Id` | `string` | Assessment identifier. |
| `AssessmentSummaryViewModel` | `StartedAt` | `DateTimeOffset` | Time the run began. |
| `AssessmentSummaryViewModel` | `CompletedAt` | `DateTimeOffset?` | Time the run finished, if available. |
| `AssessmentSummaryViewModel` | `Status` | `AssessmentStatus` | Run outcome or current state. |
| `AssessmentSummaryViewModel` | `AssetCount` | `int` | Assets represented in the assessment. |
| `AssessmentSummaryViewModel` | `FindingCount` | `int` | Findings represented in the assessment. |
| `AssessmentSummaryViewModel` | `SeveritySummary` | `SeveritySummaryViewModel` | Counts by severity for this run. |
| `AssessmentSummaryViewModel` | `Duration` | `TimeSpan?` | Recorded duration when available. |
| `AssessmentViewModel` | `Id` | `string` | Run selected for the report. |
| `AssessmentViewModel` | `OrganisationName` | `string` | Organisation covered by the report. |
| `AssessmentViewModel` | `Summary` | `AssessmentSummaryViewModel` | Report dates, outcome, duration and totals. |
| `AssessmentViewModel` | `ExecutiveSummary` | `string` | Plain-language summary of results. |
| `AssessmentViewModel` | `SeveritySummary` | `SeveritySummaryViewModel` | Severity distribution for this report. |
| `AssessmentViewModel` | `Coverage` | `CoverageViewModel` | Intended and observed assessment coverage. |
| `AssessmentViewModel` | `Findings` | `FindingViewModel[]` | Findings included in the selected report. |
| `AssessmentViewModel` | `PriorityActions` | `RemediationItemViewModel[]` | Priority work arising from the selected report. |
| `AssessmentViewModel` | `ToolExecutions` | `ToolExecutionViewModel[]` | Technical execution details. |
| `AssessmentViewModel` | `SelectedTab` | `int` | Current report tab. |
| `AssessmentViewModel` | `CanDownload` | `bool` | Whether the selected report is available for export. |

#### Remediation

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `RemediationViewModel` | `Actions` | `RemediationItemViewModel[]` | Grouped corrective actions being displayed. |
| `RemediationViewModel` | `ActionCount` | `int` | Number of distinct actions. |
| `RemediationViewModel` | `CriticalCount` | `int` | Number of critical actions. |
| `RemediationViewModel` | `AffectedAssetCount` | `int` | Number of distinct affected assets. |
| `RemediationViewModel` | `SearchText` | `string?` | Current action search. |
| `RemediationViewModel` | `SelectedSeverity` | `Severity?` | Action severity filter. |
| `RemediationViewModel` | `SelectedCategory` | `string?` | Action category filter. |
| `RemediationViewModel` | `SelectedAssessmentId` | `string?` | Assessment supplying the actions. |
| `RemediationItemViewModel` | `Id` | `string` | Identifier used to open the action. |
| `RemediationItemViewModel` | `Title` | `string` | Short description of the work to perform. |
| `RemediationItemViewModel` | `Description` | `string` | Supporting summary. |
| `RemediationItemViewModel` | `Severity` | `Severity` | Priority classification of the action. |
| `RemediationItemViewModel` | `Category` | `string` | Category used for filtering. |
| `RemediationItemViewModel` | `AffectedAssetCount` | `int` | Distinct assets associated with this action. |
| `RemediationItemViewModel` | `FindingCount` | `int` | Findings grouped under this action. |
| `RemediationItemViewModel` | `ControlReferences` | `string[]` | References to related controls. |
| `RemediationDetailViewModel` | `Id` | `string` | Selected action identifier. |
| `RemediationDetailViewModel` | `Title` | `string` | Corrective action heading. |
| `RemediationDetailViewModel` | `Severity` | `Severity` | Priority shown to the operator. |
| `RemediationDetailViewModel` | `Explanation` | `string` | Why the issue matters. |
| `RemediationDetailViewModel` | `Steps` | `string[]` | Ordered corrective steps. |
| `RemediationDetailViewModel` | `AffectedAssets` | `AssetSummaryViewModel[]` | Resources to review or change. |
| `RemediationDetailViewModel` | `Findings` | `FindingViewModel[]` | Individual findings addressed by this action. |
| `RemediationDetailViewModel` | `Evidence` | `EvidenceViewModel[]` | Evidence supporting those findings. |
| `RemediationDetailViewModel` | `Controls` | `ControlReferenceViewModel[]` | Related security controls. |
| `RemediationDetailViewModel` | `References` | `ReferenceViewModel[]` | Supporting documentation. |
| `RemediationDetailViewModel` | `CanReassess` | `bool` | Whether the operator can start verification. |

#### Settings and tools

| Class | Data property | Type | Purpose |
| --- | --- | --- | --- |
| `SettingsViewModel` | `Organisation` | `OrganisationViewModel` | Reused organisation form. |
| `SettingsViewModel` | `Infrastructure` | `InfrastructureViewModel` | Reused infrastructure form. |
| `SettingsViewModel` | `Tools` | `ToolViewModel[]` | Available tools and their configuration states. |
| `SettingsViewModel` | `System` | `SystemViewModel` | Application configuration and diagnostics. |
| `SettingsViewModel` | `SelectedTab` | `int` | Current settings section. |
| `SettingsViewModel` | `HasChanges` | `bool` | Whether there are unsaved edits. |
| `SettingsViewModel` | `IsSaving` | `bool` | Whether a save operation is active. |
| `SettingsViewModel` | `IsValid` | `bool` | Whether the edited settings are valid. |
| `ToolViewModel` | `Id` | `string` | Identifier of the tool. |
| `ToolViewModel` | `Name` | `string` | Tool display name. |
| `ToolViewModel` | `Description` | `string` | Purpose of the tool. |
| `ToolViewModel` | `Version` | `string?` | Detected version when available. |
| `ToolViewModel` | `Status` | `ToolStatus` | Readiness or attention state. |
| `ToolViewModel` | `IsInstalled` | `bool` | Whether the tool is available in the runtime. |
| `ToolViewModel` | `IsEnabled` | `bool` | Whether the operator has enabled it. |
| `ToolViewModel` | `IsConfigured` | `bool` | Whether required configuration is present. |
| `ToolViewModel` | `LastCheckedAt` | `DateTimeOffset?` | Time of the most recent readiness check. |
| `ToolViewModel` | `Message` | `string?` | Explanation of a diagnostic or configuration issue. |
| `ToolViewModel` | `DocumentationUrl` | `string?` | Link to relevant tool documentation. |

### Other shared presentation classes

These classes were defined by purpose. Their data descriptions below and the dialog catalogue specify what the user sees without introducing new field names.

| Class | Data and purpose |
| --- | --- |
| `ApplicationViewModel` | Current organisation, navigation and application state shared by the layouts. |
| `WizardViewModel` | Current step, completed steps and draft information retained across navigation. |
| `SeveritySummaryViewModel` | Critical, high, medium, low and informational counts. The dashboard emphasises the first four. |
| `CoverageViewModel` | Summary of the assessment areas and their coverage. |
| `CoverageItemViewModel` | A single assessment area and its coverage state. |
| `FindingViewModel` | Human-readable presentation of an evaluated requirement and related results. |
| `ControlReferenceViewModel` | Control identifiers and descriptions associated with a finding or action. |
| `ReferenceViewModel` | Supporting documentation and links. |
| `ToolExecutionViewModel` | Status and diagnostic details of an individual tool execution. |
| `PropertyViewModel` | Display name and value for variable asset metadata. |
| `NotificationViewModel` | User-facing notification information. |
| `InventorySummaryViewModel` | Asset totals and category counts for the inventory. |
| `ServiceSummaryViewModel` | Service information presented against an asset. |
| `SystemViewModel` | Application settings and diagnostic information shown on the System tab. |

## Runtime Requirements

### Distribution and process responsibilities

| ID | Requirement |
| --- | --- |
| RT01 | Distribute the application and packaged runtime tools in a single Docker image. A user must be able to check the installation before configuring an assessment. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT03 | The server owns configuration, tool execution, progress and results. The Blazor WebAssembly client presents state and requests operations. Closing a browser must not end a running assessment. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT05 | Report the availability, version and configuration of each tool. Distinguish a disabled tool, a missing dependency, a missing connection and an execution failure. |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. |
| RT07 | Make website, business email, internal infrastructure, provider and recovery coverage depend on available evidence. A container's location alone cannot establish complete coverage. |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. |

### Toolchain lifecycle

Use the same lifecycle for each integration, applying the stages relevant to its role.

| Stage | Expected outcome |
| --- | --- |
| Validate | Determine whether the tool, dependencies, inputs and required configuration are available. |
| Prepare | Associate the selected tool with the approved assessment inputs. |
| Execute | Run the selected operation and expose state, timing, cancellation and failure information. |
| Collect | Retain native reports and execution information, including any available partial output. |
| Parse | Read the native format, reuse compatible conversion support and validate the relevant HDF document. |
| Report | Make the results, supporting evidence and coverage limitations available to the combined report. |

### Third-party tools and reuse

The following tools were discussed for the toolchain. This catalogue distinguishes integration candidates from release commitments. Inclusion in the distributed image depends on redistribution terms, compatibility and the toolchain acceptance checks. A name in a mockup does not establish that the tool is installed or enabled.

| Area | Tools discussed | Trex responsibility |
| --- | --- | --- |
| HDF and interoperability | MITRE HDF CLI, MITRE SAF CLI, Heimdall Lite | Reuse compatible validation, conversion, comparison and viewing capabilities. Verify the data exchanged with each consumer. |
| Inventory | Naabu, existing Nmap XML reports | Reconcile available inventory observations with HDF components. Keep imported reports distinct from bundled software. The proposed Naabu path excludes the Nmap service-probe database. |
| Software and containers | Trivy, Syft, OSV-Scanner, Gitleaks, Opengrep | Associate applicable tool reports with the assessed software or image. |
| Supply-chain evidence | Cosign, SLSA Verifier, SBOM Utility | Collect and present available verification and software inventory evidence. |
| Configuration | Conftest, Goss, Checkov | Relate configuration results to applicable requirements. |
| Web, transport and email | OWASP ZAP, testssl.sh, checkdmarc | Incorporate relevant web, transport and email audit evidence. |
| Cloud and identity | Prowler, Azure Quick Review | Relate provider evidence to the selected accounts and resources. |
| OpenWAF and Goat | go-ftw, Playwright Chromium | Record behaviour in the controlled application test environment and retain the comparison evidence. |

A tool that produces no applicable evidence cannot establish that an area passed. Compatibility must be demonstrated for the actual tool, report format and HDF version used. Keep the original output available if conversion fails.

## Feature Decomposition

The five features below define the delivery boundaries. The toolchain acceptance milestone belongs to **201-toolchain**. Integrated release verifies the five features together.

| Order | Feature | Responsibilities | Completion evidence |
| --- | --- | --- | --- |
| 1 | **200-foundation** | Native HDF objects, validation, serialisation, configuration, shared operational contracts and CLI foundation. | The eight document types pass representative round-trip and validation tests. Configuration and CLI behaviour are proven before dependent work. |
| 2 | **201-toolchain** | Docker image, tool catalogue, dependencies, execution, conversion, inventory importers and whole-toolchain self-test. | Every selected integration works in its intended runtime against representative inputs. Native evidence is retained and applicable HDF output validates. The complete acceptance check passes. |
| 3a | **202-assessment** | Inventory, infrastructure, cloud, identity, web, email, software, containers, resilience and WAF assessments. | Selected assessments produce attributable evidence for approved components. Partial and unavailable coverage are visible. |
| 3b | **203-reporting** | Baselines, evaluation, grouped remediation, comparisons, consolidated reports, export and Heimdall compatibility. | The same results support summary, detail, evidence and export. Comparison distinguishes a fix from missing evidence. |
| 3c | **204-portal** | Minimal API, Blazor WebAssembly, MudBlazor, wizard, progress, overview, inventory, history, remediation, settings and tool management. | Page and dialog tests pass individually. Complete workflows pass in Chromium against the integrated service. |

### Dependencies and parallel development

1. **200-foundation** establishes the shared representations. Document types and their fixtures can be developed in parallel under the same schema and validation rules.
2. **201-toolchain** uses the foundation. Individual integrations can proceed in parallel once the common execution and conversion contracts are stable.
3. **Toolchain acceptance** must finish before work proceeds into assessment-specific behaviour. Verify the complete packaged chain, including each selected tool's execution or import path. Checking that an executable exists is insufficient.
4. **202-assessment**, **203-reporting** and **204-portal** can then proceed in parallel. Assessment categories share the toolchain. Reporting and portal work can use representative HDF fixtures while integrations are completed.
5. **Integrated release** replaces fixture-only paths with the assembled runtime and verifies the entire workflow. The operator must be able to start from the distributed image, complete an assessment, export its findings and verify changes in a later run.

### Implementation order within the features

Apply the following sequence to the relevant work in each feature. The feature dependencies above still apply. For example, portal development can use agreed report fixtures while reporting is being completed.

| Step | Deliverable | Verification |
| --- | --- | --- |
| 1 | Shared data objects and HDF representations | xUnit construction, serialisation and validation tests. |
| 2 | Toolchain execution services | xUnit interaction tests and real integration tests in the image. |
| 3 | HDF presentation projections | xUnit tests using representative fixtures. |
| 4 | Shared view models | xUnit tests for state and behaviour. |
| 5 | Application shell and theme | Chromium layout and navigation checks. |
| 6 | Reusable components | Component and Chromium tests. |
| 7 | Individual wizard view models | xUnit tests for each step. |
| 8 | Individual wizard pages | Chromium tests for each page in isolation. |
| 9 | Wizard page sequence | End-to-end navigation, validation and retained state in Chromium. |
| 10 | Assessment progress | xUnit and Chromium tests for execution state and recovery of the view. |
| 11 | Assessment report | xUnit and Chromium tests for the report and supporting details. |
| 12 | Inventory and asset details | xUnit and Chromium tests for search, filtering and drill-down. |
| 13 | Remediation and details | xUnit and Chromium tests for grouping and traceability. |
| 14 | Dashboard | xUnit and Chromium tests against the existing summaries and actions. |
| 15 | Settings | xUnit and Chromium tests for shared forms, tools and configuration. |
| 16 | Complete application workflows | Integration and end-to-end tests against the packaged runtime. |

## Test Requirements

Use test-driven development for each behaviour. Write a failing test, demonstrate the failure, implement the behaviour, demonstrate the passing test and refactor while retaining coverage. Establish data objects and their validation before dependent services. Test important service interactions before exposing them through the API. Prove each view model and page before composing the page sequence.

### Foundation and toolchain acceptance

| ID | Feature | Required evidence |
| --- | --- | --- |
| T01 | 200 | Generate the C# representations. Deserialise and reserialise representative instances of all eight HDF types. Validate both the source and round-tripped documents and check that their meaning and relationships survive. |
| T02 | 200 | Exercise valid and invalid configuration, malformed documents and missing required data. Confirm that errors are reported before dependent operations proceed. |
| T03 | 200 | Verify CLI configuration and shared service contracts. Exercise expected interactions and failure paths using xUnit. |
| T04 | 201 | Start the actual Docker image. Check tool availability, dependencies, versions, enablement and configuration. Exercise the diagnostic paths for missing or misconfigured tools. |
| T05 | 201 | Run every selected integration on a representative controlled input. Exercise import-only paths with representative files. Confirm native report collection, applicable HDF conversion, validation and attribution. |
| T06 | 201 | Exercise invalid output, failed conversion, tool failure and cancellation. Verify that results already collected remain accessible and the failed part is visible. |
| T07 | 201 | Run the full toolchain self-test from the packaged runtime. Verify the selected HDF and SAF conversions and comparisons, and test an actual exchange with the intended Heimdall consumer. Identify any incompatible path explicitly. |

**Acceptance decision for 201.** Every selected integration must have passing evidence for its role, individually and in the combined self-test. Disabled entries, version checks, mocks and unexecuted integrations cannot substitute for that evidence. A successful test of the failure path does not qualify a broken integration as operational.

### Assessment and reporting

| ID | Feature | Required evidence |
| --- | --- | --- |
| T08 | 202 | Start with business details and no supplied inventory. Verify suggestions, reviewed inclusions, exclusions and the distinction between known and inferred information. Repeated observations must not inflate asset totals. |
| T09 | 202 | Exercise the included assessment areas on controlled test inputs. Check that evidence belongs to the expected component, baseline and run. Check that unavailable provider or recovery information is shown as a coverage limitation. |
| T10 | 202 | Use the same Goat instance for the direct and OpenWAF-protected test paths. Compare expected application behaviour and the evidence attributed to each path. |
| T11 | 202, 204 | Close and reopen the browser during execution. Confirm that the same assessment continues. Exercise cancellation, failure and partial completion and verify retained results. |
| T12 | 203 | Reconcile the inventory, severity counts, report, actions and individual evidence against the same fixture. For 21 related findings across eight devices, verify one grouped action, eight distinct devices and 21 accessible findings. |
| T13 | 203 | Compare two runs with known changes. Verify that a previously failing requirement that now passes is distinguishable from one no longer assessed. |
| T14 | 203 | Validate report content, selected run, applicable formats, evidence inclusion and HDF JSON. Confirm technical and human-readable outputs agree. |

### Portal and integrated workflows

| ID | Feature | Required evidence |
| --- | --- | --- |
| T15 | 204 | Test each view model's validation, derived values, selections and actions in xUnit. Verify API operations call the expected services and do not duplicate assessment behaviour. |
| T16 | 204 | Test W01, W02 and W03 individually in Chromium, then as a sequence. Cover website suggestion and override, no website, deferred connections, Back, Edit, scope review, authorisation and duplicate-start prevention. |
| T17 | 204 | Exercise O01 and P01–P08, including empty and partial states. Verify filters, paging, parent navigation, dialogs, downloads, settings persistence, discarded changes and tool diagnostics. |
| T18 | 204 | Verify desktop, tablet and mobile layouts in Chromium. Confirm the wizard, navigation, primary actions, findings and evidence remain usable at each layout. |
| T19 | 200–204 | Start from a fresh installation. Complete setup and an assessment, review a priority action, follow it to an asset and its evidence, and export the report. Reopen Trex, reassess with the saved configuration, compare the results and reopen the original report. |

### Completion criterion

The packaged application must let an operator explain **what was assessed, what needs attention, which evidence supports that conclusion and what changed after remediation**. The operator must also be able to identify anything Trex could not assess.
