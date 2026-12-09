using CourierLab.Tests.Handover.Domain;
using Handover.Application.Ports;
using Handover.Application.Services;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Persistence;
using Xunit;

namespace CourierLab.Tests.Handover.Application;

public sealed class HandoverServiceTests
{
    private readonly InMemoryHandoverStore store = new();
    private readonly InMemoryHandoverSession session;
    private readonly FakeParticipants participants = new FakeParticipants()
        .Grant(Fixture.CourierPerson, HandoverRole.Courier)
        .Grant(Fixture.Addressee, HandoverRole.Recipient)
        .Grant(Fixture.DutyOfficer, HandoverRole.Recipient);

    public HandoverServiceTests() => session = new InMemoryHandoverSession(store);

    // сервіс від імені кур'єра
    private HandoverService Service(IUnitOfWork? unitOfWork = null) =>
        new(session, unitOfWork ?? session, new FixedActor(Fixture.CourierPerson),
            participants, new FixedClock(Fixture.ArrivalTime));

    // відкрили і зареєстрували прибуття: у сховищі ревізія 2 і одна подія
    private async Task<HandoverId> OnSiteAsync()
    {
        var id = await Service().OpenAsync(ShipmentId.New(), Fixture.Addressee);
        await Service().RegisterArrivalAsync(id, Fixture.FirstTrip);
        return id;
    }

    [Fact]
    public async Task HandOver_ToAddressee_CommitsStateAndEvent()
    {
        var id = await OnSiteAsync();

        await Service().HandOverAsync(id, Fixture.Addressee);

        var (state, revision) = store.Read(id)!.Value;
        Assert.Equal(HandoverStatus.HandedOver, state.Status);
        Assert.Equal(Fixture.Addressee, state.Receiver);
        Assert.Equal(3, revision);
        Assert.IsType<ShipmentHandedOver>(store.Published[^1]);
    }

    [Fact]
    public async Task HandOver_ToNotAuthorizedPerson_IsRefusedAndNothingCommitted()
    {
        var id = await OnSiteAsync();

        // черговий має роль одержувача, але уповноваження від адресата немає
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Service().HandOverAsync(id, Fixture.DutyOfficer));

        var (state, revision) = store.Read(id)!.Value;
        Assert.Equal(HandoverStatus.OnSite, state.Status);
        Assert.Equal(2, revision);
        Assert.IsType<ShipmentArrived>(Assert.Single(store.Published));
    }

    [Fact]
    public async Task HandOver_WhenStorageFailsBeforeCommit_LeavesStoreUnchanged()
    {
        var id = await OnSiteAsync();

        // агрегат команду прийняв, але зафіксувати не вдалося
        await Assert.ThrowsAsync<IOException>(
            () => Service(new BrokenUnitOfWork()).HandOverAsync(id, Fixture.Addressee));

        var (state, revision) = store.Read(id)!.Value;
        Assert.Equal(HandoverStatus.OnSite, state.Status);
        Assert.Equal(2, revision);
        Assert.IsType<ShipmentArrived>(Assert.Single(store.Published));
    }
}
