using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;

namespace Handover.Domain.Model.State;

// знімок агрегату для збереженн тільки дані, без поведінки і без подій\
// з нього Restore збирає агрегат назад
public sealed record HandoverState(
    HandoverId Id,
    ShipmentId Shipment,
    PersonId Addressee,
    HandoverStatus Status,
    Arrival? CurrentArrival,
    PersonId? Receiver,
    PersonId? HandedOverBy,
    Receipt? Receipt,
    System.Collections.Generic.IReadOnlyList<FailedAttempt> FailedAttempts);
