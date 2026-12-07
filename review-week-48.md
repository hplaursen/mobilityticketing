# MobilityTicketing week 48 review guide

[Repository](https://github.com/hplaursen/mobilityticketing) · [Submitted version](https://github.com/hplaursen/mobilityticketing/tree/week-48-hand-in)

Use the exact commit targeted by `week-48-hand-in`. After cloning the repository, run `git rev-parse 'week-48-hand-in^{commit}'` to print the full hash and `git switch --detach week-48-hand-in` to check it out.

## Setup and review

Use Docker Compose and .NET 8 for the Redis CLI. Run commands from the indicated lecture folder. Start one lab at a time and stop it before using another lab with the same ports.

| Topic | Setup and reset | Implementation, checks and evidence |
| --- | --- | --- |
| **NoSQL** | [Lecture 5](lecture-5/README.md). Start MongoDB, run `reset.js`, then search and validate. | [Document schema and fixture](lecture-5/database/mongodb/lecture05/setup.js), [search and cancellation checks](lecture-5/database/mongodb/lecture05/search.js), [document boundary and results](lecture-5/database/mongodb/lecture05/search-results.md). |
| **Key-value stores** | [Lecture 6](lecture-6/README.md). Reset MongoDB and run `cache invalidate` before a cold run. | [Cache-aside implementation](lecture-6/database/redis/lecture06/CacheLab/JourneyCache.cs), [lease release](lecture-6/database/redis/lecture06/CacheLab/release-lock.lua), [freshness and outage evidence](lecture-6/docs/evidence/lecture06/README.md). |
| **Database design optimization** | [Lecture 7](lecture-7/README.md). Build app and tests, then run `app reset`. Run `app scale` after reset for the large sample. | [Live projection](lecture-7/src/MobilityTicketing.Lecture07/Queries/BoardQueries.cs), [snapshot and booking](lecture-7/src/MobilityTicketing.Lecture07/BoardCommands.cs), [tests](lecture-7/tests/MobilityTicketing.Lecture07.Tests/), [design](lecture-7/docs/design.md), [SQL and measurements](lecture-7/docs/evidence/lecture07/README.md). |
| **Query optimization** | [Lecture 8](lecture-8/README.md). Run `run.sh reset` inside PostgreSQL before measuring the baseline. | [UTC range query](lecture-8/queries/candidate.sql), [index](lecture-8/queries/indexes.sql), [checks, plans and timings](lecture-8/docs/evidence.md). |
| **Transactions** | [Lecture 9](lecture-9/README.md). Reset between two-session schedules after both transactions end, then run `check`. | [Final booking function](lecture-9/sql/book.sql), [variants](lecture-9/sql/variants/), [checks](lecture-9/sql/check.sql), [A/B schedules and outcomes](lecture-9/docs/evidence.md). |

## Two decisions to discuss

1. **Project the live board on demand.** A maintained summary can serve a common window cheaply, but cancellations and renames then have to update the summary, and new windows need a strategy. Direct projection supports arbitrary UTC windows and drops the large-fixture reads from 201 to one. A published plan saves its own rows, so cancelling T102 updates the live board without changing the saved plan. [Design and measurements](lecture-7/docs/evidence/lecture07/README.md)
2. **Claim the request ID before conditionally reserving a seat.** A table lock would also serialize last-seat attempts but would make independent trips wait. With the conditional update, competing requests committed only one seat. The unique request ID returned the original booking on retry. Rolling back the first request let the waiting request book. [Competing requests and alternatives](lecture-9/docs/evidence.md)

## Limitation and next check

The cache lab invalidates one known query key. A cancellation can affect multiple overlapping windows in production. Test a delayed fill concurrently with a cancellation across two windows, including with Redis unavailable. Check which windows still show the departure and for how long. [Cache policy and observed stale result](lecture-6/docs/evidence/lecture06/README.md)
