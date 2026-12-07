using System.Text.Json;
using MobilityTicketing.Lecture07.Queries;
using MobilityTicketing.Lecture07.Contracts;
using MobilityTicketing.Lecture07.Data;
using MobilityTicketing.Lecture07.Diagnostics;

namespace MobilityTicketing.Lecture07;

public sealed class StudentApplication(string connection, TimeProvider? clock = null,
    ApplicationHooks? hooks = null, RunMeasurement? measurement = null) : ILectureApplication
{
    public string Connection { get; } = connection;
    public TimeProvider Clock { get; } = clock ?? TimeProvider.System;
    public ApplicationHooks Hooks { get; } = hooks ?? new();
    public RunMeasurement Measurement { get; } = measurement ?? new();
    public LectureDbContext CreateContext() => LectureDbContext.Create(Connection, measurement: Measurement);

    public async Task<List<RouteOverviewDto>> ReadOverviewAsync(TimeWindow window, CancellationToken ct = default)
    {
        window.Validate();
        await using var db = CreateContext();
        return await BoardQueries.OverviewAsync(db, window, ct);
    }

    public Task<CancelResult> CancelTripAsync(string tripId, CancellationToken ct = default) =>
        new BoardCommands(Connection, Clock).CancelAsync(tripId, ct);

    public Task<RenameResult> RenameRouteAsync(string routeId, string name, CancellationToken ct = default) =>
        new BoardCommands(Connection, Clock).RenameAsync(routeId, name, ct);

    public Task<BookingResult> BookTripAsync(string tripId, string requestId, CancellationToken ct = default) =>
        new BoardCommands(Connection, Clock).BookAsync(tripId, requestId, ct);

    public Task<PublishResult> PublishSnapshotAsync(string snapshotId, TimeWindow window, CancellationToken ct = default) =>
        new BoardCommands(Connection, Clock).PublishAsync(snapshotId, window, Hooks.BeforePublishCommit, ct);

    public async Task<PublishedSnapshot> ReadSnapshotAsync(string snapshotId, CancellationToken ct = default)
    {
        DatabaseSession.RequireText(snapshotId, nameof(snapshotId));
        await using var db = CreateContext();
        var snapshot = await BoardQueries.FindAsync(db, snapshotId, ct)
            ?? throw new SnapshotNotFoundException(snapshotId);
        return new PublishedSnapshot(snapshotId, snapshot.Window, snapshot.PublishedAt,
            JsonSerializer.Deserialize<List<RouteOverviewDto>>(snapshot.Rows)!);
    }
}
