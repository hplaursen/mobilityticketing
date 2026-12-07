# Redis search evidence

Reproduce the sequence with the [setup and reset commands](../../../README.md). Measurements are MongoDB calls printed by the CLI.

| Scenario | Cache result | Journey | MongoDB calls |
| --- | --- | --- | ---: |
| Cold | Miss | LAB05-T-OK | 1 |
| Warm | Hit | LAB05-T-OK | 0 |
| Both source copies cancelled, before invalidation | Hit | LAB05-T-OK (stale) | 0 |
| After invalidation | Miss | Empty list | 1 |
| Repeat empty result | Hit | Empty list | 0 |
| Eight concurrent cold requests after reset | One miss, seven hits | LAB05-T-OK | 1 total |
| Redis stopped | Source fallback | LAB05-T-OK | 1 |
| Redis restarted | Miss | LAB05-T-OK | 1 |

The cache-aside key includes the query version, city, ordered stop pair and normalized UTC endpoints. The 30-second TTL bounds how long a cached result can stay stale after a source-only update. The lab invalidates the affected key explicitly. It also deletes that key's fill lease so an earlier reader cannot set stale data after invalidation. Overlapping windows would need a way to find all affected keys in production.

A five-second token lease reduces duplicate fills. A waiting request falls back to MongoDB if the cache is still unavailable after a short wait. An expired holder cannot release its replacement's lease. An empty successful search is cached. Source errors propagate, and a Redis failure falls back to MongoDB. Booking continues to check the authoritative database.
