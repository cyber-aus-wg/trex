# Trex implementation status

Updated 25 December 2026. 200-foundation is verified locally (see its handoff). 201-toolchain is complete (see its handoff); Heimdall display of HDF 3.9.0 documents is a documented 203 follow-up.

| Feature | Command | State | Owner | Next task | Prerequisite | Handoff in feature folder |
| --- | --- | --- | --- | --- | --- | --- |
| [200-foundation](specs/200-foundation/tasks.md) | `/speckit-implement 200-foundation` | Complete | Maryanne Lynch | None (verified 24 December 2026, `dc8da9a`) | None | `handoff-200.md` |
| [201-toolchain](specs/201-toolchain/tasks.md) | `/speckit-implement 201-toolchain` | Complete | Maryanne Lynch | None (verified 25 December 2026) | 200 verified | `handoff-201.md` |
| [202-assessment](specs/202-assessment/tasks.md) | `/speckit-implement 202-assessment` | Complete | Maryanne Lynch | None (verified 25 December 2026) | 201 accepted | `handoff-202.md` |
| [203-reporting](specs/203-reporting/tasks.md) | `/speckit-implement 203-reporting` | Complete | Maryanne Lynch | None (verified 25 December 2026) | 201 accepted | `handoff-203.md` |
| [204-portal](specs/204-portal/tasks.md) | `/speckit-implement 204-portal` | In progress | Maryanne Lynch | T002 | 201 accepted | `handoff-204.md` |

**201 acceptance** · Pending. Link the verified image and per-integration results in the 201 handoff before releasing dependent features.

**Integrated release** · Waiting for 202, 203 and 204. Follow [acceptance.md](specs/acceptance.md#integrated-release). Record the candidate, owner, next check and result here. This is a shared milestone.

Use Waiting, Ready, In progress, Awaiting verification, Blocked or Complete. Promote dependent rows once the prerequisite evidence exists. Use the first unmet task rather than assuming the recorded cursor is current. Record any independent work that remains possible when a check is blocked.

## Handoff format

Create `handoff-NNN.md` when implementation starts. Use these headings.

1. **Scope and owner** — feature, owner, timestamp, source revision and candidate.
2. **Settled decisions** — contract names, dependencies, scope, tool versions or provider decisions and downstream obligations.
3. **Changes and evidence** — completed task IDs, affected files, design IDs, test commands, expected and observed results, sanitised evidence locations.
4. **Outstanding work** — unrun checks, failures, open choices, blockers, recovery and impacts on other workers.
5. **Resume** — first unchecked task, next specific action, prerequisites and files needed. On completion point to the next eligible feature or release check.
