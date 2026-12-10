using Handover.Domain.Model.ValueObjects;
using Handover.Integration.Contracts;

namespace Handover.Integration.Translation;

// захисний шар, перекладає повідомлення в наші типи
// статус рейсів не переносимо, стан змінить сам агрегат
public static class ArrivalTranslator
{
    public static HandoverId ToHandoverId(ShipmentArrivedV1 m) => new(m.HandoverId);

    public static Arrival ToArrival(ShipmentArrivedV1 m) =>
        new(new TripId(m.TripId), m.OccurredAtUtc);
}
