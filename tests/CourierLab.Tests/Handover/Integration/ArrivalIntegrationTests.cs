using CourierLab.Tests.Handover.Application;
using CourierLab.Tests.Handover.Domain;
using Handover.Application.Services;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Persistence;
using Handover.Integration.Contracts;
using Handover.Integration.Translation;
using Handover.Integration.Validation;
using Trips.Integration.Outgoing;
using Trips.Model.Entities;
using Xunit;

namespace CourierLab.Tests.Handover.Integration;

public sealed class ArrivalIntegrationTests
{
    private readonly InMemoryHandoverStore store = new();

    // сервіс вручення, годинник на годину пізніше прибуття
    private HandoverService Service()
    {
        var session = new InMemoryHandoverSession(store);
        return new HandoverService(session, session, new FixedActor(Fixture.CourierPerson),
            new FakeParticipants(), new FixedClock(Fixture.ArrivalTime.AddHours(1)));
    }

    // рейси приїхали і підготували повідомлення
    private static string ArrivedJson(HandoverId handover, Guid trip, long attempt)
    {
        var stop = TripStop.Plan(Guid.NewGuid(), trip, handover.Value, attempt);
        stop.Arrive(Fixture.ArrivalTime);
        return new OutgoingArrivals().Prepare(stop.Events[0]);
    }

    // вручення. перевірка, переклад, команда, фіксація
    private Task ApplyAsync(string json) =>
        Service().ApplyArrivalAsync<ShipmentArrivedV1>(json,
            ShipmentArrivedContract.Parse,
            ArrivalTranslator.ToHandoverId,
            ArrivalTranslator.ToArrival);

    [Fact]
    public async Task ValidMessage_RegistersArrivalAndCommits()
    {
        var id = await Service().OpenAsync(ShipmentId.New(), Fixture.Addressee);

        await ApplyAsync(ArrivedJson(id, Fixture.FirstTrip.Value, attempt: 1));

        var (state, revision) = store.Read(id)!.Value;
        Assert.Equal(HandoverStatus.OnSite, state.Status);
        Assert.Equal(Fixture.FirstTrip, state.CurrentArrival!.Trip);
        Assert.Equal(Fixture.ArrivalTime, state.CurrentArrival.At);
        Assert.Equal(2, revision);
        Assert.IsType<ShipmentArrived>(Assert.Single(store.Published));
    }

    [Fact]
    public async Task ArrivalWhenAlreadyOnSite_IsRefusedAndNothingCommitted()
    {
        var id = await Service().OpenAsync(ShipmentId.New(), Fixture.Addressee);
        await ApplyAsync(ArrivedJson(id, Fixture.FirstTrip.Value, attempt: 1));

        // ще одне прибуття поки відправлення на об'єкті, агрегат відмовляє
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ApplyAsync(ArrivedJson(id, Fixture.NextTrip.Value, attempt: 2)));

        var (state, revision) = store.Read(id)!.Value;
        Assert.Equal(Fixture.FirstTrip, state.CurrentArrival!.Trip);
        Assert.Equal(2, revision);
        Assert.Single(store.Published);
    }
}
