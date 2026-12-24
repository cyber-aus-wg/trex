# Trex contributor instructions

Trex is the CyberAus MIT-licensed audit coordinator. It combines evidence from existing tools into one assessment and a prioritised report. Keep the CLI and portal on the same services.

## Start or resume

1. Read [status.md](status.md). With `implement`, resume the active feature you own, otherwise start the lowest available number. With a named feature, honour its prerequisites. Preserve other workers’ assignments.
2. Read the [constitution](.specify/memory/constitution.md) and only the chosen folder's `handoff-NNN.md` if present, `constitution-part.md`, `spec.md`, `plan.md`, `tasks.md` and `checklist.md`. NNN is the three-digit feature number. Consult the linked parts of the [design](design/Trex-design.md) and the prerequisite's verified handoff. Reconcile the working tree and recorded test results before resuming.
3. Use the command in the status row if available. Otherwise execute that folder's tasks in order. Write and run failing tests first. Check off work only with evidence. Fix causes of failures. Keep unrun, failed and blocked checks distinct.
4. On starting, create the numbered handoff in that feature folder. Update it and your status row at each verified checkpoint and before stopping. Preserve other rows. Use the [handoff format](status.md#handoff-format).
5. With `implement` continue through eligible features and the integrated release checks until verified or genuinely blocked. Do not treat a previous session ending as completion. A named feature request stops at its own boundary.

## Dependencies and collaboration

Complete 200, then 201, including its packaged self-test and actual interoperability evidence. Only then may 202, 203 and 204 proceed concurrently. Coordinate shared changes through the owner of the affected contract. Use independent fixtures for parallel work. Run [integrated acceptance](specs/acceptance.md) once the three branches are combined. No sixth feature is required.

## Engineering

- Use the project conventions in the constitution. Keep native HDF and native tool output intact. Distinguish incomplete evidence from successful assessment.
- Before staging, merge ignore entries into the existing `.gitignore` for private prompts, `common-guidance*.md`, local credentials, build outputs, local state and raw assessment evidence. Verify the actual paths and check already-tracked files. Keep synthetic fixtures and sanitised test evidence available to contributors.
- Use controlled inputs and authorised resources. Do not implement exploit execution or automatic remediation. Preserve third-party licences and notices.
- The feature checklist is the acceptance review. Document test commands, observed results and the exact next task. A generated plan proves no implementation.
