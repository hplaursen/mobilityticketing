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
    reserved_trip text;
    booking_id bigint;
BEGIN
    SELECT * INTO trip
    FROM lab09.trips
    WHERE id = p_trip_id;

    IF NOT FOUND OR trip.status <> 'Scheduled' OR trip.reserved_seats >= trip.capacity THEN
        RAISE EXCEPTION 'No available seat on trip %', p_trip_id;
    END IF;

    UPDATE lab09.trips
    SET reserved_seats = reserved_seats + 1
    WHERE id = p_trip_id
      AND status = 'Scheduled'
      AND reserved_seats < capacity
      AND reserved_seats = trip.reserved_seats
    RETURNING id INTO reserved_trip;

    IF NOT FOUND THEN
        RAISE EXCEPTION USING ERRCODE = 'Z0901',
            MESSAGE = format('Observed count changed or trip became unavailable: %s', p_trip_id);
    END IF;

    INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
    VALUES (p_request_id, p_passenger_id, p_trip_id)
    RETURNING id INTO booking_id;

    RETURN booking_id;
END;
$$;
