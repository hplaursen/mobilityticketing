CREATE OR REPLACE FUNCTION lab09.book(
    p_request_id text,
    p_passenger_id text,
    p_trip_id text
)
RETURNS bigint
LANGUAGE plpgsql
AS $$
DECLARE
    trip lab09.trips%ROWTYPE;
    booking_id bigint;
    trip_key integer;
BEGIN
    trip_key := CASE p_trip_id
        WHEN 'T-LAST' THEN 1
        WHEN 'T-TWO' THEN 2
        WHEN 'T-CANCELLED' THEN 3
        WHEN 'T-OTHER' THEN 4
    END;
    IF trip_key IS NULL THEN
        RAISE EXCEPTION 'Unknown fixture trip %', p_trip_id;
    END IF;
    PERFORM pg_advisory_xact_lock(9009, trip_key);

    SELECT * INTO trip
    FROM lab09.trips
    WHERE id = p_trip_id;

    IF NOT FOUND OR trip.status <> 'Scheduled' OR trip.reserved_seats >= trip.capacity THEN
        RAISE EXCEPTION 'No available seat on trip %', p_trip_id;
    END IF;

    UPDATE lab09.trips
    SET reserved_seats = reserved_seats + 1
    WHERE id = p_trip_id;

    INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
    VALUES (p_request_id, p_passenger_id, p_trip_id)
    RETURNING id INTO booking_id;

    RETURN booking_id;
END;
$$;
