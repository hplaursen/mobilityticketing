# Route overview results

Run from `lecture-7`. Start PostgreSQL and build the app and tests as described in the [README](../../../README.md). Run `docker compose run --rm app reset` before the small sample. Reset and then run `app scale` before repeating the two reads on the large fixture.

| Data size | Read | Executed reads | Route entities | Trip entities | Evidence |
| --- | --- | ---: | ---: | ---: | --- |
| 4 routes / 9 trips | Lazy baseline | 5 | 4 | 9 | [SQL](logs/baseline-small.sql), [rows and counters](logs/baseline-small.json) |
| 4 routes / 9 trips | Live projection | 1 | 0 | 0 | [SQL](logs/live-small.sql), [rows and counters](logs/live-small.json) |
| 200 routes / 100,000 trips | Lazy baseline | 201 | 200 | 100,000 | [SQL](logs/baseline-large.sql), [rows and counters](logs/baseline-large.json) |
| 200 routes / 100,000 trips | Live projection | 1 | 0 | 0 | [SQL](logs/live-large.sql), [rows and counters](logs/live-large.json) |

Both strategies returned the same ordered rows at each size.

- Published `morning`, then cancelled T102 and renamed R1. The [live board](logs/live-changed.json) showed **City Ring / 1 / 06:20 UTC**. The [original plan](logs/snapshot-before.json) preserved **City Loop / 2 / 06:00 UTC** in one read. The [new plan](logs/snapshot-after.json) saved the changed values.
- Booking T201 twice with `campus-1` returned `Booked` then `AlreadyBooked` with the same receipt. A new booking of T102 returned `Cancelled` (exit 2).
- Republishing `morning` for the same window returned `AlreadyPublished`. Reusing it for 07:00–08:00 UTC returned a conflict (exit 1).
- `docker compose run --rm tests` passed **51 tests**, including [four added tests](../../../tests/MobilityTicketing.Lecture07.Tests/StudentTests.cs) and the [supplied acceptance tests](../../../tests/MobilityTicketing.Lecture07.Tests/). See the [design](../../design.md).
