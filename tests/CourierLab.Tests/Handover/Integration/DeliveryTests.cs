using System.Text.Json.Nodes;
using CourierLab.Tests.Handover.Application;
using CourierLab.Tests.Handover.Domain;
using Handover.Application.Ports;
using Handover.Application.Services;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Messaging.Inbox;
using Handover.Infrastructure.Persistence;
using Trips.Messaging.Outbox;
using Trips.Model.Entities;
using Xunit;

namespace CourierLab.Tests.Handover.Integration;

// протокол доставки: рейси з вихідною скринькою, вручення з вхідною
// усе в одному процесі і в пам'яті, перезапуск ці тести не перевіряють
public sealed class DeliveryTests
{
    private readonly InMemoryHandoverStore handovers = new();
    private readonly TripStopStore trips = new();
    private readonly FixedClock clock = new(Fixture.ArrivalTime.AddHours(1));

    // корінь композиції для тесту: з чого складається сервіс вручення
    private HandoverService ServiceFor(InMemoryHandoverSession session, IUnitOfWork? unitOfWork = null) =>
        new(session, unitOfWork ?? session, new FixedActor(Fixture.CourierPerson), new FakeParticipants(), clock);

    // вхідна скринька, можна підсунути зламану фіксацію
    private ArrivalInbox Inbox(IUnitOfWork? unitOfWork = null) =>
        new(handovers, clock, s => ServiceFor(s, unitOfWork));

    // вручення чекає рейсу, а рейси вже зафіксували прибуття разом з повідомленням
    private async Task<HandoverId> ArrivedAndStoredAsync()
    {
        var session = new InMemoryHandoverSession(handovers);
        var id = await ServiceFor(session).OpenAsync(ShipmentId.New(), Fixture.Addressee);

        var stop = TripStop.Plan(Guid.NewGuid(), Fixture.FirstTrip.Value, id.Value, attempt: 1);
        stop.Arrive(Fixture.ArrivalTime);
        trips.Save(stop);
        return id;
    }

    [Fact]
    public async Task NormalDelivery_AppliesOnceAndMarksDelivered()
    {
        var id = await ArrivedAndStoredAsync();
        var inbox = Inbox();

        var confirmed = await new OutboxPublisher(trips, json => inbox.HandleAsync(json)).PublishAsync();

        Assert.Equal(1, confirmed);
        Assert.True(Assert.Single(trips.Outbox).Delivered);
        var (state, revision) = handovers.Read(id)!.Value;
        Assert.Equal(HandoverStatus.OnSite, state.Status);
        Assert.Equal(2, revision);
        Assert.Equal(1, handovers.InboxCount);
        Assert.Single(handovers.Published);
    }

    [Fact]
    public async Task LostAcknowledgement_ThenRetry_AppliesOnce()
    {
        var id = await ArrivedAndStoredAsync();
        var inbox = Inbox();

        // одержувач усе застосував, але підтвердження загубилось
        var lossy = new OutboxPublisher(trips, async json =>
        {
            await inbox.HandleAsync(json);
            throw new IOException("acknowledgement_lost");
        });
        await Assert.ThrowsAsync<IOException>(() => lossy.PublishAsync());

        Assert.False(Assert.Single(trips.Outbox).Delivered);
        Assert.Equal(1, handovers.InboxCount);

        // повтор того самого повідомлення
        var results = new List<InboxResult>();
        var retry = new OutboxPublisher(trips, async json => results.Add(await inbox.HandleAsync(json)));
        Assert.Equal(1, await retry.PublishAsync());

        Assert.Equal(InboxResult.Duplicate, Assert.Single(results));
        Assert.True(Assert.Single(trips.Outbox).Delivered);
        var (state, revision) = handovers.Read(id)!.Value;
        Assert.Equal(HandoverStatus.OnSite, state.Status);
        Assert.Equal(2, revision);
        Assert.Equal(1, handovers.InboxCount);
        Assert.Single(handovers.Published);
    }

    [Fact]
    public async Task ReceiverFailureBeforeCommit_LeavesHandoverAndInboxUnchanged()
    {
        var id = await ArrivedAndStoredAsync();
        var json = trips.Outbox[0].Json;

        // запис падає в момент фіксації
        await Assert.ThrowsAsync<IOException>(() => Inbox(new BrokenUnitOfWork()).HandleAsync(json));

        var (state, revision) = handovers.Read(id)!.Value;
        Assert.Equal(HandoverStatus.AwaitingArrival, state.Status);
        Assert.Equal(1, revision);
        Assert.Equal(0, handovers.InboxCount);
        Assert.Empty(handovers.Published);

        // повтор після відновлення застосовується один раз
        Assert.Equal(InboxResult.Applied, await Inbox().HandleAsync(json));
        Assert.Equal(2, handovers.Read(id)!.Value.Revision);
    }

    [Fact]
    public async Task SameIdWithChangedContent_IsConflictAndChangesNothing()
    {
        var id = await ArrivedAndStoredAsync();
        var json = trips.Outbox[0].Json;
        var inbox = Inbox();
        await inbox.HandleAsync(json);
        var before = handovers.FindInbox(trips.Outbox[0].MessageId)!;

        // той самий MessageId, але інший рейс
        var changed = JsonNode.Parse(json)!.AsObject();
        changed["TripId"] = Guid.NewGuid();

        await Assert.ThrowsAsync<InvalidDataException>(() => inbox.HandleAsync(changed.ToJsonString()));

        var (state, revision) = handovers.Read(id)!.Value;
        Assert.Equal(Fixture.FirstTrip, state.CurrentArrival!.Trip);
        Assert.Equal(2, revision);
        Assert.Equal(1, handovers.InboxCount);
        Assert.Equal(before, handovers.FindInbox(before.MessageId));
    }
}
