using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MobilityTicketing.Lecture07.Contracts;
using MobilityTicketing.Lecture07.Data;
using MobilityTicketing.Lecture07.Queries;

namespace MobilityTicketing.Lecture07;

internal sealed class BoardCommands(string connection, TimeProvider clock)
{
    internal Task<CancelResult> CancelAsync(string tripId, CancellationToken ct)
    {
        DatabaseSession.RequireText(tripId, nameof(tripId));
        return DatabaseSession.WriteAsync(connection, $"cancel:{tripId}", async db =>
        {
            var trip = await DatabaseSession.LockTripAsync(db, tripId, ct);
            if (trip is null) return CancelResult.NotFound;
            if (trip.Status == "Cancelled") return CancelResult.AlreadyCancelled;
            trip.Status = "Cancelled";
            return CancelResult.Cancelled;
        }, ct);
    }

    internal Task<RenameResult> RenameAsync(string routeId, string name, CancellationToken ct)
    {
        DatabaseSession.RequireText(routeId, nameof(routeId));
        DatabaseSession.RequireText(name, nameof(name));
        return DatabaseSession.WriteAsync(connection, $"rename:{routeId}", async db =>
        {
            var route = await db.Routes.SingleOrDefaultAsync(route => route.Id == routeId, ct);
            if (route is null) return RenameResult.NotFound;
            route.Name = name.Trim();
            return RenameResult.Renamed;
        }, ct);
    }

    internal Task<BookingResult> BookAsync(string tripId, string requestId, CancellationToken ct)
    {
        DatabaseSession.RequireText(tripId, nameof(tripId));
        DatabaseSession.RequireText(requestId, nameof(requestId));
        return DatabaseSession.WriteAsync<BookingResult>(connection, $"book:{requestId}", async db =>
        {
            var existing = await db.Bookings.SingleOrDefaultAsync(row => row.RequestId == requestId, ct);
            if (existing is not null)
                return existing.TripId == tripId
                    ? new(BookingStatus.AlreadyBooked, new(requestId, tripId, existing.BookedAtUtc))
                    : new(BookingStatus.RequestConflict);

            var trip = await DatabaseSession.LockTripAsync(db, tripId, ct);
            if (trip is null) return new(BookingStatus.NotFound);
            if (trip.Status == "Cancelled") return new(BookingStatus.Cancelled);

            var bookedAt = NowUtc();
            db.Bookings.Add(new Booking { RequestId = requestId, TripId = tripId, BookedAtUtc = bookedAt });
            return new(BookingStatus.Booked, new(requestId, tripId, bookedAt));
        }, ct);
    }

    internal Task<PublishResult> PublishAsync(string id, TimeWindow window, Action? beforeCommit, CancellationToken ct)
    {
        DatabaseSession.RequireText(id, nameof(id));
        window.Validate();
        var inserted = false;
        return DatabaseSession.WriteAsync(connection, $"publish:{id}", async db =>
        {
            var existing = await BoardQueries.FindAsync(db, id, ct);
            if (existing is not null)
            {
                if (existing.Window != window) throw new SnapshotConflictException(id);
                return PublishResult.AlreadyPublished;
            }

            var rows = JsonSerializer.Serialize(await BoardQueries.OverviewAsync(db, window, ct));
            var publishedAt = NowUtc();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO lab07.published_plans (id, from_utc, to_utc, published_utc, rows)
                VALUES ({id}, {window.FromUtc}, {window.ToUtc}, {publishedAt}, CAST({rows} AS jsonb))
                """, ct);
            inserted = true;
            return PublishResult.Published;
        }, ct, () => { if (inserted) beforeCommit?.Invoke(); });
    }

    private DateTime NowUtc()
    {
        var time = clock.GetUtcNow().UtcDateTime;
        return time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
