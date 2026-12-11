using Trips.Messaging.Outbox;
using Trips.Model.Entities;
using Trips.Queries;
using Trips.ReadModels;
using Xunit;

namespace CourierLab.Tests.Trips.ReadModels;

// перевірка списку зупинок рейсу, лр 7
// ревізії задаємо явно: 1 після планування, 2 після прибуття
public sealed class StopProjectionTests
{
    private static readonly Guid Trip = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTimeOffset At = new(2026, 11, 17, 10, 0, 0, TimeSpan.FromHours(2));

    private readonly TripStopStore store = new();
    private readonly StopProjector projector = new();
    private readonly TripStopQueries queries;

    public StopProjectionTests() => queries = new TripStopQueries(projector);

    private static TripStop NewStop(long attempt = 1) =>
        TripStop.Plan(Guid.NewGuid(), Trip, Guid.NewGuid(), attempt);

    [Fact]
    public void List_FollowsArrival_AndLagsUntilImageApplied()
    {
        var stop = NewStop();
        store.Save(stop);
        projector.Apply(StopRow.From(stop, 1));
        Assert.Equal("Planned", Assert.Single(queries.ForTrip(Trip)).Status);

        // команда пройшла і збережена, а список ще старий
        stop.Arrive(At);
        store.Save(stop);
        Assert.Equal(StopStatus.Arrived, store.StatusOf(stop.Id));
        Assert.Empty(queries.ForTrip(Trip, "Arrived"));

        // передали образ, список наздогнав
        projector.Apply(StopRow.From(stop, 2));
        var row = Assert.Single(queries.ForTrip(Trip, "Arrived"));
        Assert.Equal(2, row.Revision);
        Assert.Equal(stop.HandoverId, row.HandoverId);
    }

    [Fact]
    public void Apply_SkipsDuplicateAndStale_RejectsConflict()
    {
        var stop = NewStop();
        var planned = StopRow.From(stop, 1);
        stop.Arrive(At);
        var arrived = StopRow.From(stop, 2);

        projector.Apply(arrived);
        projector.Apply(arrived);
        projector.Apply(planned);
        Assert.Equal(arrived, Assert.Single(queries.ForTrip(Trip)));

        // та сама ревізія з іншою спробою
        var error = Assert.Throws<InvalidDataException>(() => projector.Apply(arrived with { Attempt = 2 }));
        Assert.Equal("revision_conflict", error.Message);
        Assert.Equal(arrived, Assert.Single(queries.ForTrip(Trip)));
    }

    [Fact]
    public void Rebuild_FromCurrentStops_ReplacesOnlyAfterSuccess()
    {
        var first = NewStop();
        var second = NewStop(attempt: 2);
        var stale = StopRow.From(first, 1);
        first.Arrive(At);
        projector.Apply(stale);

        // запис на час перебудови зупинено, беремо поточні зупинки
        projector.Rebuild([StopRow.From(first, 2), StopRow.From(second, 1)]);
        Assert.Equal(2, queries.ForTrip(Trip).Count);
        Assert.Single(queries.ForTrip(Trip, "Arrived"));

        // перебудова з конфліктом падає, старе читання лишається
        var before = queries.ForTrip(Trip);
        Assert.Throws<InvalidDataException>(() =>
            projector.Rebuild([StopRow.From(first, 2), StopRow.From(first, 2) with { Status = "Planned" }]));
        Assert.Equal(before, queries.ForTrip(Trip));
        Assert.Equal(StopStatus.Arrived, first.Status);
    }
}
