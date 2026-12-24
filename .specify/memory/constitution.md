# Trex Constitution

## Core Principles

### I. Open-Source Foundation
Trex is a free, open-source CyberAus project under the MIT licence. Third-party software and data retain their own terms. Include only redistributable components in the image. Preserve third-party licences and notices.

### II. Single-Distribution Delivery
Provide one Docker image. Make tools available in the image or easy to install or enable where applicable. Make their availability visible. Keep delivery simple — the user can install one image, check the toolchain and enable or configure the tools they need.

### III. Test-Driven Development (NON-NEGOTIABLE)
Use test-driven development throughout. Write a failing test, demonstrate the failure, implement the behaviour, demonstrate the passing test and refactor while retaining coverage. Establish data objects and their validation before dependent services. Test important service interactions before exposing them through the API. Prove each view model and page before composing the page sequence.

### IV. Toolchain-First Integration
Prove the entire toolchain in the distributed image before developing individual assessment types. A working end-to-end path from each tool to validated evidence is the first major delivery milestone. Use existing tools wherever possible. Trex owns the work of running them together, translating unsupported outputs, relating results to assets and explaining what needs attention.

### V. HDF Interoperability
Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats.

### VI. CLI and Portal Parity
Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. The server owns configuration, tool execution, progress and results. The Blazor WebAssembly client presents state and requests operations.

### VII. Evidence Integrity
Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. Missing evidence must never count as a pass.

## Additional Constraints

### Technology Stack
- **Backend**: .NET Minimal API
- **Frontend**: Blazor WebAssembly with MudBlazor
- **Distribution**: Single Docker image
- **Data Format**: MITRE HDF (HDF 3.9)
- **Testing**: xUnit, TDD

### Security Requirements
- Do not implement exploit execution or automatic remediation
- Keep the assessment within the reviewed scope and exclusions
- Suggestions do not confer authority to assess a resource
- Use controlled inputs and authorised resources

### Performance Standards
- Keep the application accessible to a user without a detailed inventory
- Defer optional connections and technical settings
- Handle progress, cancellation and errors both for the run and for contributing tools

## Development Workflow

### Implementation Order
1. **200-foundation**: Native HDF objects, validation, serialisation, configuration, shared operational contracts and CLI foundation
2. **201-toolchain**: Docker image, tool catalogue, dependencies, execution, conversion, inventory importers and whole-toolchain self-test
3. **202-assessment**: Inventory, infrastructure, cloud, identity, web, email, software, containers, resilience and WAF assessments
4. **203-reporting**: Baselines, evaluation, grouped remediation, comparisons, consolidated reports, export and Heimdall compatibility
5. **204-portal**: Minimal API, Blazor WebAssembly, MudBlazor, wizard, progress, overview, inventory, history, remediation, settings and tool management

### Parallel Development Rules
- Document types and their fixtures can be developed in parallel under the same schema and validation rules
- Individual integrations can proceed in parallel once the common execution and conversion contracts are stable
- Toolchain acceptance must finish before work proceeds into assessment-specific behaviour
- 202-assessment, 203-reporting and 204-portal can proceed in parallel after toolchain acceptance

### Quality Gates
- All tasks in tasks.md must be completed and marked [X]
- Implementation must be validated against specification, plan, and test coverage
- Extension hooks must be dispatched or skipped according to the rules
- Completion must be reported to user with summary of completed work

## Governance

**Version**: 1.0.0 | **Ratified**: 2026-12-24 | **Last Amended**: 2026-12-24

**Constitution supersedes all other practices.** Amendments require documentation, approval, migration plan.

**All PRs/reviews must verify compliance.** Complexity must be justified. Use [CONSTITUTION.md](.specify/memory/constitution.md) for runtime development guidance.
