CREATE OR REPLACE FUNCTION lab09.book(
    p_request_id text,
    p_passenger_id text,
    p_trip_id text
)
RETURNS bigint
LANGUAGE plpgsql
AS $$
DECLARE
    booking lab09.bookings%ROWTYPE;
    reserved_trip text;
BEGIN
    -- Claim the request before changing capacity. The unique index arbitrates
    -- concurrent retries, including requests that name different trips.
    INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
    VALUES (p_request_id, p_passenger_id, p_trip_id)
    ON CONFLICT (request_id) DO NOTHING
    RETURNING * INTO booking;

    IF NOT FOUND THEN
        SELECT * INTO STRICT booking
        FROM lab09.bookings
        WHERE request_id = p_request_id;

        IF booking.passenger_id IS DISTINCT FROM p_passenger_id
           OR booking.trip_id IS DISTINCT FROM p_trip_id THEN
            RAISE EXCEPTION 'Request % already belongs to a different passenger or trip', p_request_id;
        END IF;

        RETURN booking.id;
    END IF;

    UPDATE lab09.trips
    SET reserved_seats = reserved_seats + 1
    WHERE id = p_trip_id
      AND status = 'Scheduled'
      AND reserved_seats < capacity
    RETURNING id INTO reserved_trip;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'No available seat on trip %', p_trip_id;
    END IF;

    -- A rejection aborts the insert as well. The caller owns the transaction.
    RETURN booking.id;
END;
$$;
