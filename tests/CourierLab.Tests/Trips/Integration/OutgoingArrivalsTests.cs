using System.Text.Json;
using Trips.Integration.Outgoing;
using Trips.Model.Entities;
using Xunit;

namespace CourierLab.Tests.Trips.Integration;

public sealed class OutgoingArrivalsTests
{
    [Fact]
    public void Arrive_PreparesMessageAndKeepsItUntilAcknowledged()
    {
        // рейс приїхав на зупинку, перша спроба
        var stop = TripStop.Plan(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), attempt: 1);
        var at = new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.FromHours(2));
        stop.Arrive(at);
        var outgoing = new OutgoingArrivals();

        var json = outgoing.Prepare(Assert.Single(stop.Events));

        // у JSON усі поля, код ARRIVED, час у UTC
        var m = JsonSerializer.Deserialize<ShipmentArrivedMessage>(json)!;
        Assert.Equal(stop.Events[0].EventId, m.MessageId);
        Assert.Equal(1, m.Version);
        Assert.Equal(stop.HandoverId, m.HandoverId);
        Assert.Equal(m.HandoverId, m.CorrelationId);
        Assert.Equal(1, m.Revision);
        Assert.Equal("ARRIVED", m.StateCode);
        Assert.Equal(TimeSpan.Zero, m.OccurredAtUtc.Offset);

        // поки не підтвердили, повтор дає той самий текст
        Assert.Equal(json, outgoing.Resend(m.MessageId));
        outgoing.Acknowledge(m.MessageId);
        Assert.Empty(outgoing.Pending);
    }
}
