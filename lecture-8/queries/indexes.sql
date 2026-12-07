-- Route-only trial: run this statement by itself.
-- create index trips_route_idx on lab08.trips (route_id);

-- Replace the trial index with the chosen index.
drop index if exists lab08.trips_route_idx;
create index if not exists trips_scheduled_route_departure_idx
    on lab08.trips (route_id, scheduled_departure_utc, id)
    where status = 'Scheduled';
