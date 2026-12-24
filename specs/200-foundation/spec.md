# 200-foundation · HDF contracts, configuration and CLI

**Feature specification · 24 December 2026 · Planned**  
[Design](../../design/Trex-design.md) · [Local constitution](constitution-part.md) · [Plan](plan.md)

## Purpose and scope

Establish the shared data and execution contracts used by every feature. A contributor must be able to validate HDF documents and exercise configuration and CLI dispatch before any third-party tool is integrated.

This feature establishes contracts and the CLI composition root. Tool binaries and self-test belong to 201, assessment decisions to 202, report production to 203 and the web host to 204.

**Entry condition.** No feature prerequisites. Start with the saved design and the public repository constitution.

## Prioritised user scenarios

### US1 · Exchange native HDF (P1)

A contributor can load and re-emit a supported document without losing assessment information.

**Priority rationale.** Every subsequent integration depends on correct HDF exchange.

**Independent test.** Use one valid and one invalid fixture per document family, independently of a scanner or portal.

1. **Given** a valid document, **when** it is loaded and emitted, **then** the result validates against its schema and preserves identifiers, values and relationships
2. **Given** a malformed or invalid instance, **when** validation runs, **then** the fault is visible and no later consumer is called

### US2 · Reuse reviewed configuration (P1)

An operator can save valid organisation, service, tool and scope choices and recover them on the next run.

**Priority rationale.** Repeatable assessments depend on retaining the intended configuration.

**Independent test.** Save settings to an isolated real store and reopen them in a fresh host.

1. **Given** a business email and optional website, **when** the user accepts or corrects the suggestion, **then** the saved configuration reflects the final selection
2. **Given** a previous valid configuration, **when** a replacement fails validation, **then** the stored valid settings remain usable

### US3 · Exercise the CLI boundary (P2)

An operator can validate configuration and invoke the shared operations from a terminal.

**Priority rationale.** The CLI provides the first executable boundary for 201.

**Independent test.** Launch the compiled process for valid configuration, invalid configuration and unsupported input. Use an instrumented service double for dispatch until 201.

1. **Given** a valid command, **when** the handler receives it, **then** the intended shared operation is called once with validated settings
2. **Given** an invalid request, **when** the CLI processes it, **then** the user receives an actionable diagnostic and there is no execution side effect

## Functional requirements

| ID | Story | Required behaviour | Design checks |
| --- | --- | --- | --- |
| 200-R01 | US1 | Support generation, loading, validation and semantic round-trip for all eight listed HDF types. | T01 T02 |
| 200-R02 | US2 | Define validated configuration and execution contracts, then prove the supported behaviour of the durable configuration adapter. | T02 T03 |
| 200-R03 | US3 | Compose the CLI host, shared operation interfaces and diagnostics. Expose the extension points required for subsequent execution, progress and cancellation. | T03 |

### Applicable design requirements

Only the responsibilities assigned above belong to this feature. Shared requirements are verified again at integration.

| Source | Requirement |
| --- | --- |
| C01 | Trex is a free, open-source CyberAus project under the MIT licence. Third-party software and data retain their own terms. Include only redistributable components in the image. |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. |
| C04 | Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats. |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |
| FR02 | Collect the organisation name, business email and website. Accept a website with or without a scheme. Support an organisation without a website. |
| FR03 | Derive the email and website domains. Suggest a website from the business email domain, allow corrections and preserve entries on Back. |
| FR06 | Show organisation details, included and unconfigured services, scope, exclusions and warnings before starting. Allow edits and require the authorisation acknowledgement. Prevent duplicate submissions. |
| FR07 | Save organisation and infrastructure configuration for reuse. Settings must reuse the setup forms. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. |

## Data and relationships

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

### Operational boundaries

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

## Edge cases

- A schema-valid partial document can legitimately lack optional data. Round-trip tests preserve the distinction permitted by the schema.
- A website may be absent or supplied without a scheme. A corrected website takes precedence over a suggestion.
- Malformed input, invalid scope or missing required settings must stop the affected operation before any tool runs.
- An existing historical record must remain readable after editing current configuration.

## Success criteria

- **SC01 · US1** — All eight valid document families survive validation and round-trip. Invalid fixtures fail at the intended boundary.
- **SC02 · US2** — Valid settings survive a restart. Invalid inputs do not call a protected dependency or overwrite the last valid configuration.
- **SC03 · US3** — A process test proves a valid configuration path, a rejected request and exactly one dispatch for a valid service call.

## Assumptions and decisions

NEEDS CLARIFICATION — the design leaves the durable provider, exact CLI syntax and schema generation utility open. Record the chosen compatible options in the handoff with evidence from the round-trip and restart tests. Do not treat provider choices as new product requirements.
