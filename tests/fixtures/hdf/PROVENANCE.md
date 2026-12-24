# HDF fixtures

Valid examples are unmodified copies from https://github.com/mitre/hdf-libs, tag `v3.9.0`
(commit `11deec454e1c37cd1a96f4083e2f68d544a9c273`), Apache-2.0, Copyright The MITRE Corporation.
Licence text: `src/CyberAus.Trex/Hdf/Schemas/LICENSE.md`. They are public sample data.
Invalid cases are derived from them inside the tests, one named fault at a time.

| Fixture | Upstream path |
| --- | --- |
| `results-valid.json` | `hdf-converters/converters/sarif-to-hdf/fixtures/expected/osv-scanner-2.5.1.sarif.hdf.json` |
| `baseline-valid.json` | `hdf-fixtures/baseline/win2022-stig.json` |
| `system-valid.json` | `hdf-converters/converters/oscal-to-hdf/fixtures/expected/ssp-example.json.hdf.json` |
| `plan-valid.json` | `hdf-converters/converters/oscal-to-hdf/fixtures/expected/sap-fedramp.json.hdf.json` |
| `amendments-valid.json` | `hdf-fixtures/amendments/multi-cve-amendments.json` |
| `evidence-package-valid.json` | `hdf-engine/testdata/evidence/package.json` |
| `comparison-valid.json` | `hdf-cli/cmd/hdf/cmd/testdata/evidence-verify/comparison.json` |
| `requirement-change-event-valid.json` | `hdf-cli/internal/mcp/tools/testdata/change-event.json` |
