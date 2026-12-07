# Query optimization notes

PostgreSQL 17.12. Five measured runs per case after one warm-up. Times are execution times. Buffers are shared hits / reads at the top execution node.

| Route | Query / active index | Median ms | Range ms | Plan | Buffers | Check |
| --- | --- | ---: | ---: | --- | ---: | --- |
| R-7 | Baseline / primary key | 3.426 | 3.384–3.482 | Sequential scan, date filter, sort | 1007 / 0 | Pass |
| R-7 | Rewrite / primary key | 2.871 | 2.814–2.934 | Sequential scan, range filter, sort | 1007 / 0 | Pass |
| R-7 | Rewrite / route-only | 0.779 | 0.718–0.831 | Bitmap scan by route, date and status filter, sort | 1011 / 0 | Pass |
| R-7 | Rewrite / partial composite | 0.048 | 0.046–0.061 | Ordered index scan, stops at 20 | 23 / 0 | Pass |
| R-0 | Baseline / primary key | 6.747 | 6.645–6.837 | Sequential scan, date filter, top-N sort | 1007 / 0 | Pass |
| R-0 | Rewrite / primary key | 2.905 | 2.813–2.925 | Sequential scan, range filter, top-N sort | 1007 / 0 | Pass |
| R-0 | Rewrite / route-only | 2.642 | 2.624–2.747 | Sequential scan, range filter, top-N sort | 1007 / 0 | Pass |
| R-0 | Rewrite / partial composite | 0.051 | 0.047–0.058 | Ordered index scan, stops at 20 | 24 / 0 | Pass |

Each check matched the ordered first 20 and the full day (38 rows for R-7, 991 for R-0).

## Index choice

Keep the partial B-tree on `(route_id, scheduled_departure_utc, id)` for scheduled trips (4,408 kB). It applies the route and UTC range in index order and avoids a sort on both routes. The route-only index (832 kB) helped R-7, but PostgreSQL skipped it for R-0.

A scheduled insert adds an index entry. Rescheduling changes its key. Cancellation removes the trip from the indexed set. Each change adds write work.

- AI prompt — “Vil du lave denne” (Lecture 8, week 44).
- Accepted the half-open UTC range. The full-day checks matched the baseline, including the midnight and final-microsecond cases.

## Partitioning

| Read | Plain table | Partitions accessed | Same result |
| --- | --- | --- | --- |
| October count | Index-only scan | `validations_oct` only, sequential scan | 40,889 events |
| Ticket 100 history | Sequential scan and sort | `validations_sep`, `validations_oct`, `validations_nov`, then sort | 12 events, zero differing rows |

Choose monthly partitions for monthly retention, where an entire expired month can be dropped. October reporting pruned two partitions and took 2.376 ms versus 2.258 ms on the plain table. Ticket support scanned all three months because the lookup had no date condition.
