# Trex

Trex is a CyberAus audit coordinator for an organisation's infrastructure. It is designed to run existing free and open-source tools, combine their evidence into one assessment and produce one prioritised report of what to fix.

> **Status: early development.** The foundation (shared contracts and CLI) is in progress. The behaviour described below is the design, not yet a working product. See [status.md](status.md) for current progress.

## What it is intended to do

An operator starts with a business email address and website, adds the services they know about, reviews the scope and confirms they are authorised to assess it. Trex then aims to answer four questions.

1. **What do we have?** An inventory of assets and services.
2. **What did we actually assess?** Coverage, including what was only partly checked or remains unknown. Missing evidence never counts as a pass.
3. **What should we fix first, and where?** Findings grouped into corrective actions, linked to affected assets and evidence. For example, 21 update findings on eight devices become one action, "Install security updates".
4. **Did the changes resolve it?** Reassessment and comparison that distinguish a verified fix from a result that is merely absent.

Planned coverage includes internal networks, web and email, cloud and identity, software and containers, backup and recovery, and WAF behaviour (OpenWAF).

## How it is designed

- One Docker image with a command-line interface and a responsive web portal, both using the same services.
- Existing tools do the scanning. Candidates include Trivy, Naabu, OWASP ZAP, testssl.sh and Prowler; the shipped selection is not yet decided.
- Assessment data is held in MITRE's Heimdall Data Format (HDF), and native tool output is preserved.

Trex does not execute exploits, patch or change assessed systems, or produce an overall security score.

## More information

- [Design document](design/Trex-design.md)
- [Using the CLI that exists today](docs/foundation.md)
- [Contributor instructions and tool set](AGENTS.md)
- [Integrated acceptance](specs/acceptance.md)

## Licence

Trex is MIT-licensed. Third-party software and data keep their own terms.
