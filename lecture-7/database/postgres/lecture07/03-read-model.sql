create table lab07.published_plans (
    id text primary key check (btrim(id) <> ''),
    from_utc timestamptz not null,
    to_utc timestamptz not null,
    published_utc timestamptz not null,
    rows jsonb not null check (jsonb_typeof(rows) = 'array'),
    check (to_utc > from_utc and to_utc - from_utc <= interval '24 hours')
);
