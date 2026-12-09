using Handover.Domain.Model.Entities;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.ValueObjects;

namespace CourierLab.Tests.Handover.Domain;

// готуємо вручення в потрібному стані, час фіксований
internal static class Fixture
{
    public static readonly System.DateTimeOffset ArrivalTime =
        new(2026, 11, 17, 10, 0, 0, System.TimeSpan.FromHours(2));

    public static readonly PersonId Addressee = new(System.Guid.Parse("11111111-1111-1111-1111-111111111111"));
    public static readonly PersonId DutyOfficer = new(System.Guid.Parse("22222222-2222-2222-2222-222222222222"));
    public static readonly PersonId CourierPerson = new(System.Guid.Parse("55555555-5555-5555-5555-555555555555"));
    public static readonly TripId FirstTrip = new(System.Guid.Parse("33333333-3333-3333-3333-333333333333"));
    public static readonly TripId NextTrip = new(System.Guid.Parse("44444444-4444-4444-4444-444444444444"));

    public static readonly Actor Courier = new(CourierPerson, HandoverRole.Courier);
    public static readonly Actor AddresseeRecipient = new(Addressee, HandoverRole.Recipient);
    public static readonly Actor DutyOfficerRecipient = new(DutyOfficer, HandoverRole.Recipient);

    public static ShipmentHandover Awaiting() =>
        ShipmentHandover.Open(HandoverId.New(), ShipmentId.New(), Addressee);

    public static ShipmentHandover OnSite()
    {
        var handover = Awaiting();
        handover.RegisterArrival(new Arrival(FirstTrip, ArrivalTime));
        return handover;
    }

    public static ShipmentHandover HandedOver()
    {
        var handover = OnSite();
        handover.HandOver(Courier, AddresseeRecipient, new Receipt(Addressee, ArrivalTime.AddMinutes(10)));
        return handover;
    }

    // знімок усього стану, щоб після відмови перевірити, що нічого не змінилось
    public static Snapshot Take(ShipmentHandover h) => new(
        h.Status,
        h.CurrentArrival,
        h.Receiver,
        h.HandedOverBy,
        h.Receipt,
        h.FailedAttempts.ToArray(),
        h.Events.ToArray());

    internal sealed record Snapshot(
        HandoverStatus Status,
        Arrival? CurrentArrival,
        PersonId? Receiver,
        PersonId? HandedOverBy,
        Receipt? Receipt,
        FailedAttempt[] FailedAttempts,
        HandoverEvent[] Events)
    {
        public void AssertSameAs(Snapshot other)
        {
            Xunit.Assert.Equal(Status, other.Status);
            Xunit.Assert.Equal(CurrentArrival, other.CurrentArrival);
            Xunit.Assert.Equal(Receiver, other.Receiver);
            Xunit.Assert.Equal(HandedOverBy, other.HandedOverBy);
            Xunit.Assert.Equal(Receipt, other.Receipt);
            Xunit.Assert.Equal(FailedAttempts, other.FailedAttempts);
            Xunit.Assert.Equal(Events, other.Events);
        }
    }
}
