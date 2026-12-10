using Trips.Messaging.Outbox;
using Trips.Model.Entities;
using Xunit;

namespace CourierLab.Tests.Trips.Integration;

public sealed class OutboxTests
{
    [Fact]
    public void SaveFailureBeforeCommit_LeavesNoStatusAndNoOutbox()
    {
        var store = new TripStopStore();
        var stop = TripStop.Plan(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), attempt: 1);
        stop.Arrive(new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.FromHours(2)));

        // впало перед записом: ні стану, ні повідомлення
        Assert.Throws<IOException>(() => store.Save(stop, failBeforeCommit: true));
        Assert.Null(store.StatusOf(stop.Id));
        Assert.Empty(store.Outbox);

        // нормальний запис: стан і повідомлення разом
        store.Save(stop);
        Assert.Equal(StopStatus.Arrived, store.StatusOf(stop.Id));
        var item = Assert.Single(store.Undelivered);
        Assert.Equal(stop.Events[0].EventId, item.MessageId);
    }
}
