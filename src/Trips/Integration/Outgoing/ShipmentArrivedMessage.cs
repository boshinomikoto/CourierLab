using System.Text.Json;
using Trips.Model.Events;

namespace Trips.Integration.Outgoing;

// повідомлення, яке рейси відправляють назовні
// це їхній власний тип, про вручення рейси нічого не знають
public sealed record ShipmentArrivedMessage(
    Guid MessageId,
    int Version,
    Guid CorrelationId,
    Guid HandoverId,
    Guid TripId,
    long Revision,
    DateTimeOffset OccurredAtUtc,
    string StateCode);

// черга вихідних повідомлень
// тримає JSON поки одержувач не підтвердить, щоб можна було надіслати ще раз
public sealed class OutgoingArrivals
{
    private readonly Dictionary<Guid, string> pending = [];

    public IReadOnlyCollection<Guid> Pending => pending.Keys;

    // з події робимо повідомлення і перетворюємо в JSON
    // ARRIVED означає тільки прибуло, вручати чи ні вирішує вручення
    public string Prepare(StopReached reached)
    {
        var message = new ShipmentArrivedMessage(
            MessageId: reached.EventId,
            Version: 1,
            CorrelationId: reached.HandoverId,
            HandoverId: reached.HandoverId,
            TripId: reached.TripId,
            Revision: reached.Attempt,
            OccurredAtUtc: reached.At.ToUniversalTime(),
            StateCode: "ARRIVED");

        var json = JsonSerializer.Serialize(message);
        pending[message.MessageId] = json;
        return json;
    }

    // повторна відправка дає той самий текст
    public string Resend(Guid messageId) =>
        pending.TryGetValue(messageId, out var json)
            ? json
            : throw new InvalidOperationException("Такого непідтвердженого повідомлення немає.");

    // одержувач підтвердив, більше не тримаємо
    public void Acknowledge(Guid messageId)
    {
        if (!pending.Remove(messageId))
            throw new InvalidOperationException("Такого непідтвердженого повідомлення немає.");
    }
}
