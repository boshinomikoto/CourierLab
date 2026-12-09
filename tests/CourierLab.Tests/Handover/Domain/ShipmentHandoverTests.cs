using Handover.Domain.Model.Entities;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.ValueObjects;
using Xunit;

namespace CourierLab.Tests.Handover.Domain;

public sealed class ShipmentHandoverTests
{
    [Fact]
    public void RegisterArrival_WhenAwaiting_MovesOnSiteAndRaisesEvent()
    {
        var handover = Fixture.Awaiting();

        handover.RegisterArrival(new Arrival(Fixture.FirstTrip, Fixture.ArrivalTime));

        Assert.Equal(HandoverStatus.OnSite, handover.Status);
        var arrived = Assert.IsType<ShipmentArrived>(Assert.Single(handover.Events));
        Assert.Equal(Fixture.FirstTrip, arrived.Trip);
    }

    // правило 1: віддаємо тільки одержувачу і тільки під розписку

    [Fact]
    public void HandOver_ToAddresseeWithReceipt_Succeeds()
    {
        var handover = Fixture.OnSite();
        var idBefore = handover.Id;
        var receipt = new Receipt(Fixture.Addressee, Fixture.ArrivalTime.AddMinutes(10));

        handover.HandOver(Fixture.Courier, Fixture.AddresseeRecipient, receipt);

        Assert.Equal(HandoverStatus.HandedOver, handover.Status);
        Assert.Equal(idBefore, handover.Id);
        Assert.Equal(Fixture.Addressee, handover.Receiver);
        Assert.Equal(Fixture.CourierPerson, handover.HandedOverBy);
        Assert.Equal(receipt, handover.Receipt);
        var handed = Assert.IsType<ShipmentHandedOver>(handover.Events[^1]);
        Assert.False(handed.ByAuthorization);
    }

    [Fact]
    public void HandOver_ToDutyOfficerAuthorizedByAddressee_Succeeds()
    {
        var handover = Fixture.OnSite();
        var authorization = new Authorization(Fixture.Addressee, Fixture.DutyOfficer);

        handover.HandOver(
            Fixture.Courier,
            Fixture.DutyOfficerRecipient,
            new Receipt(Fixture.DutyOfficer, Fixture.ArrivalTime.AddMinutes(10)),
            authorization);

        Assert.Equal(HandoverStatus.HandedOver, handover.Status);
        Assert.Equal(Fixture.DutyOfficer, handover.Receiver);
        var handed = Assert.IsType<ShipmentHandedOver>(handover.Events[^1]);
        Assert.True(handed.ByAuthorization);
    }

    [Fact]
    public void HandOver_ToDutyOfficerWithoutAuthorization_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            Fixture.DutyOfficerRecipient,
            new Receipt(Fixture.DutyOfficer, Fixture.ArrivalTime.AddMinutes(10))));

        before.AssertSameAs(Fixture.Take(handover));
    }

    [Fact]
    public void HandOver_WhenReceiptSignedByAnotherPerson_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            Fixture.AddresseeRecipient,
            new Receipt(Fixture.DutyOfficer, Fixture.ArrivalTime.AddMinutes(10))));

        before.AssertSameAs(Fixture.Take(handover));
    }

    [Fact]
    public void HandOver_BeforeArrival_RejectsWithoutChanges()
    {
        var handover = Fixture.Awaiting();
        var before = Fixture.Take(handover);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            Fixture.AddresseeRecipient,
            new Receipt(Fixture.Addressee, Fixture.ArrivalTime)));

        before.AssertSameAs(Fixture.Take(handover));
    }

    [Fact]
    public void HandOver_WhenReceiptSignedBeforeArrival_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            Fixture.AddresseeRecipient,
            new Receipt(Fixture.Addressee, Fixture.ArrivalTime.AddSeconds(-1))));

        before.AssertSameAs(Fixture.Take(handover));
    }

    // ролі: хто вручає і хто отримує

    [Fact]
    public void HandOver_ByNonCourier_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);
        var notCourier = new Actor(Fixture.DutyOfficer, HandoverRole.Recipient);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            notCourier,
            Fixture.AddresseeRecipient,
            new Receipt(Fixture.Addressee, Fixture.ArrivalTime.AddMinutes(10))));

        before.AssertSameAs(Fixture.Take(handover));
    }

    [Fact]
    public void HandOver_ToAddresseeWithoutRecipientRole_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);
        var addresseeAsCourier = new Actor(Fixture.Addressee, HandoverRole.Courier);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            addresseeAsCourier,
            new Receipt(Fixture.Addressee, Fixture.ArrivalTime.AddMinutes(10))));

        before.AssertSameAs(Fixture.Take(handover));
    }

    // правило 2: невдале вручення записуємо з причиною

    [Fact]
    public void RecordFailedAttempt_WhenOnSite_ReturnsToAwaitingAndRaisesEvent()
    {
        var handover = Fixture.OnSite();

        handover.RecordFailedAttempt(Fixture.Courier, FailureReason.NotAuthorized, Fixture.ArrivalTime.AddMinutes(15));

        Assert.Equal(HandoverStatus.AwaitingArrival, handover.Status);
        Assert.Null(handover.CurrentArrival);
        var attempt = Assert.Single(handover.FailedAttempts);
        Assert.Equal(FailureReason.NotAuthorized, attempt.Reason);
        Assert.Equal(Fixture.CourierPerson, attempt.RecordedBy);
        var failed = Assert.IsType<HandoverFailed>(handover.Events[^1]);
        Assert.Equal(FailureReason.NotAuthorized, failed.Reason);
    }

    [Fact]
    public void RecordFailedAttempt_WithUndefinedReason_RejectsWithoutChanges()
    {
        var handover = Fixture.OnSite();
        var before = Fixture.Take(handover);

        Assert.Throws<System.ArgumentException>(() => handover.RecordFailedAttempt(
            Fixture.Courier, (FailureReason)99, Fixture.ArrivalTime.AddMinutes(15)));

        before.AssertSameAs(Fixture.Take(handover));
    }

    [Fact]
    public void FailedAttempt_ThenNextArrival_AllowsHandoverToAddressee()
    {
        var handover = Fixture.OnSite();
        handover.RecordFailedAttempt(Fixture.Courier, FailureReason.RecipientAbsent, Fixture.ArrivalTime.AddMinutes(15));
        var nextArrival = Fixture.ArrivalTime.AddDays(1);

        handover.RegisterArrival(new Arrival(Fixture.NextTrip, nextArrival));
        handover.HandOver(
            Fixture.Courier,
            Fixture.AddresseeRecipient,
            new Receipt(Fixture.Addressee, nextArrival.AddMinutes(5)));

        Assert.Equal(HandoverStatus.HandedOver, handover.Status);
        Assert.Single(handover.FailedAttempts);
        Assert.Equal(4, handover.Events.Count);
    }

    // після вручення вже нічого не міняється

    [Fact]
    public void HandedOver_RejectsSecondHandoverWithoutChanges()
    {
        var handover = Fixture.HandedOver();
        var before = Fixture.Take(handover);
        var authorization = new Authorization(Fixture.Addressee, Fixture.DutyOfficer);

        Assert.Throws<System.InvalidOperationException>(() => handover.HandOver(
            Fixture.Courier,
            Fixture.DutyOfficerRecipient,
            new Receipt(Fixture.DutyOfficer, Fixture.ArrivalTime.AddHours(1)),
            authorization));

        before.AssertSameAs(Fixture.Take(handover));
    }
}
