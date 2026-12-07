# Route overview design

```text
Live window → routes + filtered trip aggregates → RouteOverviewDto
Publish → transaction → lock plan ID → live projection → saved plan → commit
Read published plan → plan ID → window, publication time and saved JSON rows
Book → transaction → lock request ID → replay check → lock current trip → receipt → commit
Cancel → transaction → lock the same trip → update its status → commit
Rename → transaction → update the route name → commit
```

The live board projects the route name, scheduled count and earliest departure directly from source tables for the requested UTC window. A cancellation updates the trip alone. The following read sees the change, and an arbitrary window uses the same query. A maintained summary could make one fixed window cheaper to read. It would also require invalidation on cancellation, departure moves and route renames, plus a strategy for windows without summaries.

An eager-loading `Include` in one query can load routes and their trip columns and materialize both entity types. A split include adds a read. The projection uses one read and returns one aggregate row per route, including routes with no departures, with no route or trip entities loaded.

Publication saves the values, window and timestamp atomically as one JSON-backed row. An ID/window retry preserves that row. Booking checks the receipt first, then locks the current trip before accepting a new request.
