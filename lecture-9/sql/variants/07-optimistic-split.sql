-- Run after unsafe-read.sql in the same transaction to use its observed count.
WITH reserved AS (
    UPDATE lab09.trips
    SET reserved_seats = reserved_seats + 1
    WHERE id = :'trip_id'
      AND status = 'Scheduled'
      AND reserved_seats < capacity
      AND reserved_seats = :seen_reserved
    RETURNING id
)
INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
SELECT :'request_id', :'passenger_id', id FROM reserved
RETURNING id;
