# The last seat

PostgreSQL 17.12. A and B were separate database sessions. Each experiment began with a reset after the previous transactions ended. Waits were observed in `pg_stat_activity` and checked with `pg_blocking_pids`.

RC = Read Committed, RR = Repeatable Read, S = Serializable. Final pairs are **reserved seats / booking rows**. Unlisted trips ended at 0/0. For the competing calls, A booked first and stayed open while B called. A then ended its transaction. B committed success and rolled back errors.

| Experiment | Level | Statement order and wait | Result and final state |
| --- | --- | --- | --- |
| 1. Stale overwrite | RC | Both read 0. A writes and commits, then B writes and commits. No wait. | Both get IDs (1 and 2). T-LAST 1/2. |
| 1. Unchecked increment | RC | Same order, with `reserved_seats + 1`. No wait. | B gets `23514` at 2 seats for capacity 1. The next insert gets `25P02` in the aborted transaction. B rolls back. T-LAST 1/1 (A). |
| 2. Conditional, A commits | RC | B waits on A's transaction during the update. | B gets `P0001`. T-LAST 1/1 (A). |
| 2. Conditional, A rolls back | RC | Same update wait. | B gets ID 2. T-LAST 1/1 (B). |
| 3. Row lock, A commits | RC | B waits at `FOR UPDATE` on T-LAST. | B gets `P0001`. T-LAST 1/1 (A). |
| 3. Row lock, A rolls back | RC | Same row lock wait. | B gets ID 2. T-LAST 1/1 (B). |
| 3. Row lock, different trips | RC | A holds T-LAST. B books T-OTHER and commits before A commits. No wait. | T-LAST 1/1 (A), T-OTHER 1/1 (B). |
| 3. Table lock, A commits | RC | B waits for the exclusive lock on `trips`. | B gets `P0001`. T-LAST 1/1 (A). |
| 3. Table lock, A rolls back | RC | Same relation lock wait. | B gets ID 2. T-LAST 1/1 (B). |
| 3. Table lock, different trips | RC | B requests T-OTHER and waits for A's table lock, then books after A commits. | T-LAST 1/1 (A), T-OTHER 1/1 (B). |
| 3. Advisory lock, A commits | RC | B waits on advisory key (9009, 1). | B gets `P0001`. T-LAST 1/1 (A). |
| 3. Advisory lock, A rolls back | RC | Same advisory lock wait. | B gets ID 2. T-LAST 1/1 (B). |
| 3. Advisory bypass | RC | A takes (9009, 1). B reads 0 without that lock. A books. B's unsafe update waits on A's transaction, then writes 1 after A commits. | Both commit. T-LAST 1/2. |
| 3. Deadlock | RC | A locks T-LAST, B locks T-OTHER. A waits for T-OTHER, then B requests T-LAST. | B gets `40P01` (`deadlock detected`). Both roll back. All 0/0. |
| 3. Consistent lock order | RC | Both request T-LAST first, then T-OTHER. B waits for A to commit and takes both locks in order. | Both commit. All 0/0. |
| 4. Optimistic, T-TWO | RC | Both read 0. A writes and commits. B's guarded write affects 0 rows. B rolls back, reads 1 in a fresh transaction, then books. No wait. | IDs 1 and 2. T-TWO 2/2. |
| 4. Optimistic, T-LAST, A commits | RC | B reads the last committed count and waits at its update. | B gets `Z0901` after A commits. T-LAST 1/1 (A). |
| 4. Optimistic, T-LAST, fresh retry | RC | B retries in a fresh transaction after the stale-count error. No wait on retry. | B gets `P0001` for the now-full trip. T-LAST 1/1 (A). |
| 4. Optimistic, T-LAST, A rolls back | RC | Same update wait. | B gets ID 2. T-LAST 1/1 (B). |
| 5. Original sequence | RR | Both read 0. A writes and commits. B writes, rolls back on error, starts over and reads 1 (full). No wait. | B gets `40001` (`could not serialize access due to concurrent update`). T-LAST 1/1 (A). |
| 5. Original sequence | S | Same order and full-transaction retry. No wait. | B gets `40001` (`could not serialize access due to concurrent update`). T-LAST 1/1 (A). |
| 6. Final function, last seat, A commits | RC | Different request IDs. B waits at the capacity update. | B gets `P0001`. T-LAST 1/1 (A). |
| 6. Final function, last seat, A rolls back | RC | Same update wait. | B gets ID 2. T-LAST 1/1 (B). |
| 6. Committed replay and mismatches | RC | A books T-LAST and commits. B replays, then tries a different passenger and a different trip in separate transactions. No wait. | Replay returns 1. Both mismatches get `P0001`. T-LAST 1/1 (A), T-OTHER 0/0. |
| 6. Concurrent replay, A commits | RC | Both call `book('repeat-A', 'passenger-A', 'T-TWO')`. B waits on A's transaction at the unique request claim. | Both return ID 1. T-TWO 1/1. |
| 6. Concurrent replay, A rolls back | RC | Same unique request wait. | A's ID 1 is rolled back. B commits ID 2. T-TWO 1/1. |
| 6. Rejected new requests | RC | A commits on T-LAST. B attempts cancelled, missing and full trips in separate transactions. No wait. | `P0001`, `23503`, `P0001`. T-LAST 1/1 (A), all other counters unchanged. |
| 7. AI review replay | RR | B reads count 0, waits at the unique claim, then retries the entire transaction after A commits. | `40001` on first attempt. Retry returns ID 1. T-TWO 1/1. |

The experiment runner continued through each `\i` script after an error, so the insert after the failed update also reported `25P02` in the increment, RR and Serializable runs.

## Findings

1. B wrote its stale `0 + 1`. At RC, wrapping a prior read and later write in a transaction gives atomicity, but the availability decision can be stale. The row CHECK accepts 1 within capacity and cannot count booking rows. An unconditional increment hits the CHECK. If a booking insert had already committed separately, the failed increment would leave that booking behind.
2. The conditional UPDATE decides capacity. After a competing writer finishes, PostgreSQL rechecks its WHERE clause. A zero-row result means the trip is missing, cancelled or full, without distinguishing the cause.
3. Row locks block competing work on the same row until transaction end. Holding a row longer increases that wait. The table lock also blocks bookings for different trips. Advisory locks require cooperation, and the UPDATE still takes its ordinary row lock. After `40P01`, retry the whole transaction with one consistent lock order.
4. The optimistic check can wait for a writer. Zero rows may mean that the observed count changed while capacity remained, as it did on T-TWO. A count that changes and returns to its former value passes the comparison. A version incremented on every relevant change would expose that intervening write.
5. Both higher levels reject stale writes to this same row. PostgreSQL RR can still allow write skew across separate rows. Serializable detects dependency patterns that would violate a serial order. Protecting this counter alone does not establish safety for multi-row rules. On `40001` at either level, retry all reads and writes in a fresh transaction with the same request ID, up to three total attempts with a short jittered delay. If all fail, show a temporary booking failure. Keep external payment out of the database retry loop and use a payment idempotency key so repeated attempts cannot charge twice. [PostgreSQL 17 transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html)
6. The unique constraint makes the request claim atomic, even when two sessions both see no prior booking. Different request IDs still need the conditional capacity update. An error rolls back the claim along with the seat change. An ID is confirmed on commit. Rolled-back inserts can leave identity gaps. The supplied checks passed, including replays after cancellation and rollback after the function returned an ID.

## 7. AI review

**Model** — Codex (GPT-6), separate review agent.

**Prompt** — Review PostgreSQL 17 booking concurrency using the supplied schema, final `lab09.book` and actual RC trace where A and B replay the same request and both return ID 1 after A commits. Find one case that trace misses. Give the exact A/B sequence, waits, SQLSTATE and final counters.

**Review** — Establish B's Repeatable Read snapshot while the original booking is uncommitted. B should wait at the unique index, then get `40001` after A commits. A new transaction should return the original ID.

**Prediction before running** — B's first snapshot will show zero bookings. The unique check will wait for A, then reject B's stale snapshot. A full retry will see and return ID 1 with one booking and one reserved seat on T-TWO.

**Actual output** (relevant lines)

```text
A> BEGIN ISOLATION LEVEL REPEATABLE READ;
A> SELECT lab09.book('review-replay', 'passenger-A', 'T-TWO');
A< 1
B> BEGIN ISOLATION LEVEL REPEATABLE READ;
B> SELECT count(*) FROM lab09.bookings WHERE request_id = 'review-replay';
B< 0
B> SELECT lab09.book('review-replay', 'passenger-A', 'T-TWO');
WAIT B: transactionid blocked by lecture09-A
A> COMMIT;
B< ERROR:  40001: could not serialize access due to concurrent update
B> ROLLBACK;
B> BEGIN ISOLATION LEVEL REPEATABLE READ;
B> SELECT count(*) FROM lab09.bookings WHERE request_id = 'review-replay';
B< 1
B> SELECT lab09.book('review-replay', 'passenger-A', 'T-TWO');
B< 1
B> COMMIT;
FINAL reserved/bookings T-CANCELLED:0/0 T-LAST:0/0 T-OTHER:0/0 T-TWO:1/1
FINAL bookings 1|review-replay|passenger-A|T-TWO
```

**Conclusion** — Accepted the review finding. A concurrent replay can require a full retry at Repeatable Read. The retry returned the existing booking without reserving another seat. The function stayed as written. Payment integration and load with more than two booking sessions were outside these tests.
