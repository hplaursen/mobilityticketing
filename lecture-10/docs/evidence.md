# Lecture 10 evidence

## Predictions

- Three voting members: `w: majority` needs two members and `w: 1` needs only the primary. A secondary may return the same notice or lag.
- After the primary stops: a secondary can serve a local read. A majority write may time out during the election and should succeed after a replacement is elected.
- Two members: `w: 3` should time out after about two seconds. A primary read may still find the insert.
- One demoted survivor: a primary read and majority verification should fail to select a primary. A secondary read should find BASE-MAJ. Both writes should fail to select a writable primary, regardless of `w`.
- After recovery: successful writes should match, the requests sent without a primary and NEVER-SENT should be absent, and ACK-ALL may be present despite its acknowledgement error.

## Observations

Full JSON, including status snapshots, settings, exits and errors, is in [experiments.jsonl](experiments.jsonl). Successful notice reads returned the requested ID with `tripId: "T102"`, `status: "Cancelled"` and `sourceVersion: 2`. Local reads used the requested read preference with no fallback. Client retries were disabled.

| State | Operation and settings | Observed |
| --- | --- | --- |
| Three members | Status via mongo1 | mongo1 primary, mongo2 and mongo3 secondary |
| Three members | Write BASE-MAJ, `w: majority` | `Acknowledged`, 51 ms |
| Three members | Write BASE-ONE, `w: 1` | `Acknowledged`, 38 ms |
| Three members | Read BASE-MAJ, primary then secondary, local | Both `Present`, 41 and 52 ms |
| mongo1 stopped | Read BASE-MAJ, secondary, local | `Present`, 38 ms |
| mongo1 stopped | Write FAILOVER-01, `w: majority` | `Acknowledged`, 454 ms including selection |
| Two members | Status via mongo2 | mongo2 primary, mongo3 secondary |
| Two members | Write FAILOVER-02, `w: majority` | `Acknowledged`, 52 ms |
| Two members | Write ACK-ALL, `w: 3`, `wtimeout: 2000` | `UnknownWriteOutcome`, code 64 `WriteConcernFailed`, 2,054 ms. Server response has `n: 1` and `wtimeout: true`. |
| Two members | Read ACK-ALL, primary, local | `Present`, 39 ms |
| Three again | Status via mongo1 | mongo2 primary, mongo1 and mongo3 secondary |
| One member | Status via mongo2 after step-down | mongo2 secondary, mongo1 and mongo3 unreachable |
| One member | Read BASE-MAJ, primary, local | `UnknownReadFailure`, 3,032 ms, exit 1 |
| One member | Read BASE-MAJ, secondary, local | `Present` with expected notice, 39 ms |
| One member | Write NO-MAJ-ONE, `w: 1` | `UnknownWriteOutcome`, 3,033 ms, exit 1 |
| One member | Write NO-MAJ-MAJ, `w: majority` | `UnknownWriteOutcome`, 3,039 ms, exit 1 |
| One member | Verify BASE-MAJ, primary, majority | `UnknownReadFailure`, 3,034 ms, exit 1 |
| Recovered | Status, check, write RECOVERED-01 at `w: majority` | mongo2 primary, two secondaries, 7 checks passed, write `Acknowledged` |

Both baseline reads returned the same notice at the time of the test. A secondary can still lag. With one voter left, the client had no primary for the primary-only operations. Those four failures reported `getaddrinfo EAI_AGAIN mongo1` around the 3,000 ms selection timeout. Lowering `w` cannot make a secondary writable.

## Read-only verification after recovery

Primary read preference with majority read concern.

| IDs | Earlier write | Verification |
| --- | --- | --- |
| BASE-MAJ, BASE-ONE, FAILOVER-01, FAILOVER-02, RECOVERED-01 | `Acknowledged` | `PresentMatches` |
| ACK-ALL | `UnknownWriteOutcome` | `PresentMatches` |
| NO-MAJ-ONE, NO-MAJ-MAJ | `UnknownWriteOutcome` | `AbsentAtVerification` |
| NEVER-SENT | Control | `AbsentAtVerification` |

ACK-ALL's timeout means MongoDB did not confirm three acknowledgements. The local read showed the insert on the primary and the later majority read confirmed its contents. The one-member verification failure was an unknown result. The subsequent absence results came from successful reads and describe that observation only.


## Application policy

| Operation | During an authoritative-data outage | What the user sees | After recovery |
| --- | --- | --- | --- |
| Journey search | Serve cached timetables with their age. Avoid asserting live availability. | Timetable may be out of date. | Refresh from the source and apply cancellations in source-version order. |
| Ticket purchase | Pause confirmation and payment until PostgreSQL can validate the current trip and commit. | Purchase temporarily unavailable, or pending if the result is uncertain. | Verify the original request ID before retrying or charging. |
| Reporting | Use the last verified snapshot for provisional reports. Defer final reports. | Data cutoff and provisional status. | Reconcile source data and rerun before publishing the final report. |

The secondary could serve a local read when no primary was available, so search can stay available with a freshness warning. That read can lag and cannot establish that a trip is still bookable.

## AI second opinion

**Prompt and model** — Codex (GPT-6), separate reviewer. Given `compareChange` and the actual ACK-ALL write (code 64, `n:1`) and primary read (`Present` with the cancellation), challenge the interpretation or propose a missing end-to-end check.

**Suggested test and prediction** — Insert `AI-CONFLICT-01` with majority acknowledgement and the same trip and version but `status: "Scheduled"`. I expect a primary local read to report `Present` and the majority verifier to report `PresentConflicts` with exit 1.

**Actual and decision** — The seed was acknowledged. The local read returned `Present` (45 ms, exit 0), while verification returned `PresentConflicts` (38 ms, exit 1). Both returned the document with `status: "Scheduled"`. Accept the finding and verify the full payload before declaring an uncertain operation successful. This test did not simulate permanent loss of the host.
