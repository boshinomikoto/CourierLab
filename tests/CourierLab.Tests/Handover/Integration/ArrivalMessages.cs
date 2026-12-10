using System.Text.Json;
using Handover.Integration.Contracts;

namespace CourierLab.Tests.Handover.Integration;

// готові повідомлення для тестів контракту
internal static class ArrivalMessages
{
    // час перевірки, через годину після прибуття
    public static readonly DateTimeOffset Now = new(2026, 11, 17, 9, 0, 0, TimeSpan.Zero);

    public static ShipmentArrivedV1 Valid()
    {
        var handover = Guid.NewGuid();
        return new ShipmentArrivedV1
        {
            MessageId = Guid.NewGuid(),
            Version = 1,
            CorrelationId = handover,
            HandoverId = handover,
            TripId = Guid.NewGuid(),
            Revision = 1,
            OccurredAtUtc = Now.AddHours(-1),
            StateCode = "ARRIVED"
        };
    }

    public static string Json(ShipmentArrivedV1 m) => JsonSerializer.Serialize(m);
}
