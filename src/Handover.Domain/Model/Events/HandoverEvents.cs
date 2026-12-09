using Handover.Domain.Model.ValueObjects;

namespace Handover.Domain.Model.Events;

// спільний предок усіх подій «Вручення»
public abstract record HandoverEvent(HandoverId HandoverId, System.DateTimeOffset OccurredAt);

// відправлення приїхало, можна вручати
public sealed record ShipmentArrived(HandoverId HandoverId, TripId Trip, System.DateTimeOffset OccurredAt)
    : HandoverEvent(HandoverId, OccurredAt);

// віддали одержувачу під розписку
public sealed record ShipmentHandedOver(
    HandoverId HandoverId,
    ShipmentId Shipment,
    PersonId Receiver,
    PersonId Courier,
    bool ByAuthorization,
    System.DateTimeOffset OccurredAt)
    : HandoverEvent(HandoverId, OccurredAt);

// вручити не вийшло. рейси по цій події ставлять відправлення
// в наступний рейс 
public sealed record HandoverFailed(
    HandoverId HandoverId,
    ShipmentId Shipment,
    TripId Trip,
    FailureReason Reason,
    System.DateTimeOffset OccurredAt)
    : HandoverEvent(HandoverId, OccurredAt);
