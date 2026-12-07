using Microsoft.EntityFrameworkCore;
using MobilityTicketing.Lecture07.Contracts;
using MobilityTicketing.Lecture07.Data;

namespace MobilityTicketing.Lecture07.Queries;

internal static class BoardQueries
{
    internal static Task<List<RouteOverviewDto>> OverviewAsync(
        LectureDbContext db, TimeWindow window, CancellationToken ct) =>
        (from route in db.Routes
         let departures = route.Trips.Where(trip => trip.Status == "Scheduled"
             && trip.DepartureUtc >= window.FromUtc && trip.DepartureUtc < window.ToUtc)
         orderby route.Id
         select new RouteOverviewDto(route.Id, route.Name,
             departures.Count(), departures.Min(trip => (DateTime?)trip.DepartureUtc)))
        .ToListAsync(ct);

    internal static Task<StoredPlan?> FindAsync(LectureDbContext db, string id, CancellationToken ct) =>
        db.Database.SqlQuery<StoredPlan>($"""
            SELECT from_utc AS "FromUtc", to_utc AS "ToUtc",
                   published_utc AS "PublishedAt", rows::text AS "Rows"
            FROM lab07.published_plans WHERE id = {id}
            """).SingleOrDefaultAsync(ct);

    internal sealed record StoredPlan(DateTime FromUtc, DateTime ToUtc, DateTime PublishedAt, string Rows)
    {
        internal TimeWindow Window => new(FromUtc, ToUtc);
    }
}
