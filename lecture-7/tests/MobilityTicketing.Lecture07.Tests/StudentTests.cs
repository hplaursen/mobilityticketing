using MobilityTicketing.Lecture07.Contracts;
using Xunit;

namespace MobilityTicketing.Lecture07.Tests;

[Trait("Category", "Student")]
public class StudentTests : Fixture
{
    [Fact]
    public async Task Concurrent_distinct_publications_keep_their_own_windows()
    {
        var later = new TimeWindow(Utc(7, 0), Utc(8, 0));
        await Task.WhenAll(App.PublishSnapshotAsync("morning", TimeWindow.Morning),
            App.PublishSnapshotAsync("later", later));
        var morning = await App.ReadSnapshotAsync("morning");
        var afternoon = await App.ReadSnapshotAsync("later");
        Assert.Equal(TimeWindow.Morning, morning.Window);
        AssertRows(Baseline, morning.Routes);
        Assert.Equal(later, afternoon.Window);
        Assert.Equal(Utc(7, 0), afternoon.Routes[0].NextDepartureUtc);
    }

    [Fact]
    public async Task Booking_retry_returns_the_stored_clock_precision()
    {
        Clock.Now = Clock.Now.AddTicks(7);
        var first = await App.BookTripAsync("T201", "request");
        Clock.Now = Clock.Now.AddMinutes(1);
        var retry = await App.BookTripAsync("T201", "request");
        Assert.Equal(first.Receipt, retry.Receipt);
        Assert.Equal(BookingStatus.AlreadyBooked, retry.Status);
    }

    [Fact]
    public async Task Already_published_plan_does_not_run_the_write_hook()
    {
        await App.PublishSnapshotAsync("saved", TimeWindow.Morning);
        var readOnlyRetry = new StudentApplication(Connection, Clock, new ApplicationHooks
        {
            BeforePublishCommit = () => throw new InvalidOperationException("Unexpected insert")
        });
        Assert.Equal(PublishResult.AlreadyPublished,
            await readOnlyRetry.PublishSnapshotAsync("saved", TimeWindow.Morning));
    }

    [Fact]
    public async Task Booking_does_not_change_live_departure_counts()
    {
        await App.BookTripAsync("T201", "request");
        AssertRows(Baseline, await App.ReadOverviewAsync(TimeWindow.Morning));
    }
}
