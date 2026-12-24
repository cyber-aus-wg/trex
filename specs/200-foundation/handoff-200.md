# 200-foundation · Handoff

**Feature**: 200-foundation
**Owner**: Maryanne Lynch
**Timestamp**: 2026-12-24
**Source revision**: Initial (no commits yet)
**Candidate**: None yet

## Settled decisions

- **Tech stack**: .NET 10, xUnit, Shouldly, NSubstitute, System.Text.Json, Microsoft.Extensions, CommandLineParser, Spectre.Console
- **Project structure**: `src/CyberAus.Trex/`, `src/Trex.Cli/`, `src/CyberAus.Trex.Services/`, `tests/Trex.Tests/`, `tests/Trex.Cli.Tests/`, `scripts/`, `tests/fixtures/hdf/`
- **HDF version**: 3.9, eight document types
- **Storage**: File-based JSON for configuration (isolated real provider)
- **CLI framework**: CommandLineParser with Spectre.Console for output
- **Test framework**: xUnit with Shouldly assertions, NSubstitute for service doubles

## Changes and evidence

### T001 — Scope and handoff

- Created `specs/200-foundation/handoff-200.md`
- Updated `status.md` with 200-foundation row
- Source files already exist: 8 HDF types, Configuration types, Enums, Serialization, Validation, Services, CLI host, Runtime providers
- No test files yet — will be created in subsequent tasks

### T002 — Project structure

- Solution and project files exist
- Test projects exist with all required dependencies
- Fixture directories need to be created: `tests/fixtures/hdf/`
- Baseline tests will be created in subsequent tasks

## Outstanding work

- T003–T007: US1 — HDF document types, validation, round-trip
- T008–T012: US2 — Configuration and configuration provider
- T013–T016: US3 — CLI host and dispatch
- T017–T019: Acceptance and handoff

## Resume

**Next task**: T003 — US1 Red tests for all eight HDF document families
**Action**: Create parameterised test fixtures and red tests for generation, loading, validation and round-trip of all eight HDF types
**Prerequisites**: Project structure from T002
**Files needed**: `tests/Trex.Tests/`, `tests/fixtures/hdf/`, `src/Trex/`
