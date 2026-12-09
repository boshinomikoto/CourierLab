using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Participants.Domain.Model.Entities;
using Participants.Domain.Model.ValueObjects;
using Xunit;

namespace CourierLab.Tests.Scenarios;

// наскрізний сценарій на два контексти. спершу «Учасники» підтверджують роль,
// і тільки тоді «Вручення» отримує Actor. модулі один про одного не знають,
// тому перетворення робимо тут, поза обома моделями
public sealed class RegistrationToHandoverTests
{
    private static readonly System.DateTimeOffset ArrivalTime =
        new(2026, 11, 17, 10, 0, 0, System.TimeSpan.FromHours(2));

    private static Actor ConfirmActor(Participant participant, ParticipantRole role, HandoverRole asRole)
    {
        if (!participant.CanActAs(role))
            throw new System.InvalidOperationException("Учасник не може діяти в цій ролі.");
        return new Actor(new PersonId(participant.Id.Value), asRole);
    }

    private static (ShipmentHandover Handover, Participant Courier, Participant Addressee) Prepare()
    {
        var courier = Participant.Register(ParticipantId.New(), new FullName("Петренко Іван"), ParticipantRole.Courier);
        var addressee = Participant.Register(ParticipantId.New(), new FullName("Коваль Олена"), ParticipantRole.Recipient);
        var handover = ShipmentHandover.Open(HandoverId.New(), ShipmentId.New(), new PersonId(addressee.Id.Value));
        handover.RegisterArrival(new Arrival(TripId.New(), ArrivalTime));
        return (handover, courier, addressee);
    }

    [Fact]
    public void RegisteredCourier_HandsOverToRegisteredAddressee()
    {
        var (handover, courier, addressee) = Prepare();
        var courierActor = ConfirmActor(courier, ParticipantRole.Courier, HandoverRole.Courier);
        var recipientActor = ConfirmActor(addressee, ParticipantRole.Recipient, HandoverRole.Recipient);

        handover.HandOver(courierActor, recipientActor, new Receipt(recipientActor.Person, ArrivalTime.AddMinutes(5)));

        Assert.Equal(HandoverStatus.HandedOver, handover.Status);
        Assert.Equal(courierActor.Person, handover.HandedOverBy);
    }
}
