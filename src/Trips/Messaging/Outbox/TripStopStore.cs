using Trips.Integration.Outgoing;
using Trips.Model.Entities;

namespace Trips.Messaging.Outbox;

// сховище рейсів у пам'яті: стан зупинок і вихідна скринька
// стан і повідомлення записуються разом, інакше між ними може все впасти
public sealed class TripStopStore
{
    private Dictionary<Guid, StopStatus> stops = [];
    private Dictionary<Guid, OutboxItem> outbox = [];
    private readonly object gate = new();

    // який стан зупинки записаний, якщо не записаний то null
    public StopStatus? StatusOf(Guid stopId)
    {
        lock (gate) return stops.TryGetValue(stopId, out var status) ? status : null;
    }

    // уся вихідна скринька
    public IReadOnlyList<OutboxItem> Outbox
    {
        get { lock (gate) return outbox.Values.ToArray(); }
    }

    // ще не підтверджені повідомлення
    public IReadOnlyList<OutboxItem> Undelivered
    {
        get { lock (gate) return outbox.Values.Where(i => !i.Delivered).ToArray(); }
    }

    // зберегти зупинку разом з повідомленнями про її події
    // failBeforeCommit імітує падіння перед самим записом, для тесту
    public void Save(TripStop stop, bool failBeforeCommit = false)
    {
        ArgumentNullException.ThrowIfNull(stop);
        lock (gate)
        {
            // готуємо нові копії, старі поки не чіпаємо
            var nextStops = new Dictionary<Guid, StopStatus>(stops) { [stop.Id] = stop.Status };
            var nextOutbox = new Dictionary<Guid, OutboxItem>(outbox);
            foreach (var reached in stop.Events)
                if (!nextOutbox.ContainsKey(reached.EventId))
                    // JSON робимо тим самим кодом з лр 5
                    nextOutbox[reached.EventId] = new OutboxItem(
                        reached.EventId, new OutgoingArrivals().Prepare(reached), false);

            if (failBeforeCommit)
                throw new IOException("simulated_failure");

            // момент фіксації: стан і скринька міняються разом
            stops = nextStops;
            outbox = nextOutbox;
        }
    }

    // одержувач підтвердив, ставимо позначку
    public void MarkDelivered(Guid messageId)
    {
        lock (gate)
        {
            if (!outbox.TryGetValue(messageId, out var item))
                throw new InvalidOperationException("Такого повідомлення у скриньці немає.");
            outbox = new Dictionary<Guid, OutboxItem>(outbox) { [messageId] = item with { Delivered = true } };
        }
    }
}
