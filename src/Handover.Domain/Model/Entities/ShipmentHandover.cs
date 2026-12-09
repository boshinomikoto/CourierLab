using Handover.Domain.Model.Events;
using Handover.Domain.Model.State;
using Handover.Domain.Model.ValueObjects;

namespace Handover.Domain.Model.Entities;

// у якому стані зараз вручення
public enum HandoverStatus
{
    // ще не на об'єкті: їде або чекає наступного рейсу
    AwaitingArrival,
    // привезли на об'єкт, чекаємо одержувача
    OnSite,
    // вручено, далі нічого не змінюється
    HandedOver,
}

// корінь агрегату Вручення відправлення».
// вручає тільки кур'єр, отримує тільки одержувач, і то лише адресат
// або той, кого адресат уповноважив, і лише під розписку
// якщо вручити не вийшло кур'єр записує невдалу спробу з причиною
public sealed class ShipmentHandover
{
    private readonly System.Collections.Generic.List<FailedAttempt> failedAttempts = [];
    private readonly System.Collections.Generic.List<HandoverEvent> events = [];

    public HandoverId Id { get; }
    public ShipmentId Shipment { get; }
    public PersonId Addressee { get; }
    public HandoverStatus Status { get; private set; }
    public Arrival? CurrentArrival { get; private set; }
    public PersonId? Receiver { get; private set; }
    public PersonId? HandedOverBy { get; private set; }
    public Receipt? Receipt { get; private set; }

    public System.Collections.Generic.IReadOnlyList<FailedAttempt> FailedAttempts => failedAttempts.AsReadOnly();
    public System.Collections.Generic.IReadOnlyList<HandoverEvent> Events => events.AsReadOnly();

    private ShipmentHandover(HandoverId id, ShipmentId shipment, PersonId addressee)
    {
        Id = id;
        Shipment = shipment;
        Addressee = addressee;
        Status = HandoverStatus.AwaitingArrival;
    }

    // відкриваємо вручення для прийнятого відправлення.
    // адресата передає «Приймання» (факт 3 на карті)
    public static ShipmentHandover Open(HandoverId id, ShipmentId shipment, PersonId addressee)
    {
        System.ArgumentNullException.ThrowIfNull(id);
        System.ArgumentNullException.ThrowIfNull(shipment);
        System.ArgumentNullException.ThrowIfNull(addressee);
        return new ShipmentHandover(id, shipment, addressee);
    }

    // «Рейси» повідомили, що відправлення на об'єкті (факт 4)
    public void RegisterArrival(Arrival arrival)
    {
        System.ArgumentNullException.ThrowIfNull(arrival);
        if (Status != HandoverStatus.AwaitingArrival)
            throw new System.InvalidOperationException(
                "Прибуття можна зареєструвати лише для відправлення, яке очікує доставлення.");

        CurrentArrival = arrival;
        Status = HandoverStatus.OnSite;
        events.Add(new ShipmentArrived(Id, arrival.Trip, arrival.At));
    }

    // вручаємо відправлення. спершу перевіряємо, що діє кур'єр, що відправлення на місці,
    // що одержувач є адресатом або має від нього уповноваження
    // і що розписку підписав саме він. тільки потім щось змінюємо
    public void HandOver(Actor courier, Actor recipient, Receipt receipt, Authorization? authorization = null)
    {
        System.ArgumentNullException.ThrowIfNull(courier);
        System.ArgumentNullException.ThrowIfNull(recipient);
        System.ArgumentNullException.ThrowIfNull(receipt);

        if (courier.Role != HandoverRole.Courier)
            throw new System.InvalidOperationException("Вручати відправлення може лише кур'єр.");

        if (recipient.Role != HandoverRole.Recipient)
            throw new System.InvalidOperationException(
                "Отримати відправлення може лише учасник у ролі одержувача.");

        if (Status != HandoverStatus.OnSite || CurrentArrival is null)
            throw new System.InvalidOperationException(
                "Вручити можна лише відправлення, доставлене на об'єкт.");

        PersonId receiver = recipient.Person;
        bool isAddressee = receiver == Addressee;
        if (!isAddressee && (authorization is null || !authorization.Allows(Addressee, receiver)))
            throw new System.InvalidOperationException(
                "Вручити можна лише адресату або особі, яку адресат уповноважив.");

        if (receipt.SignedBy != receiver)
            throw new System.InvalidOperationException("Розписку має підписати сам одержувач.");

        if (receipt.SignedAt < CurrentArrival.At)
            throw new System.InvalidOperationException(
                "Розписка не може бути підписана раніше прибуття відправлення.");

        Receiver = receiver;
        HandedOverBy = courier.Person;
        Receipt = receipt;
        Status = HandoverStatus.HandedOver;
        events.Add(new ShipmentHandedOver(Id, Shipment, receiver, courier.Person, !isAddressee, receipt.SignedAt));
    }

    // кур'єр записує, що вручити не вийшло. відправлення знову чекає рейсу,
    // а HandoverFailed іде «Рейсам» (факт 6)
    public void RecordFailedAttempt(Actor courier, FailureReason reason, System.DateTimeOffset recordedAt)
    {
        System.ArgumentNullException.ThrowIfNull(courier);
        if (courier.Role != HandoverRole.Courier)
            throw new System.InvalidOperationException("Невдалу спробу може зафіксувати лише кур'єр.");

        if (Status != HandoverStatus.OnSite || CurrentArrival is null)
            throw new System.InvalidOperationException(
                "Невдалу спробу можна зафіксувати лише для відправлення на об'єкті.");

        var attempt = new FailedAttempt(CurrentArrival.Trip, CurrentArrival.At, reason, recordedAt, courier.Person);

        failedAttempts.Add(attempt);
        CurrentArrival = null;
        Status = HandoverStatus.AwaitingArrival;
        events.Add(new HandoverFailed(Id, Shipment, attempt.Trip, reason, recordedAt));
    }

    // знімок поточного стану для сховища. події сюди не входять:
    // вони йдуть окремо і тільки після фіксації
    public HandoverState ToState() => new(
        Id, Shipment, Addressee, Status, CurrentArrival, Receiver, HandedOverBy, Receipt,
        failedAttempts.ToArray());

    // відновлюємо агрегат зі збереженого стану. команди тут не виконуються
    // і нових подій немає, зате перевіряємо, що стан узгоджений сам із собою
    public static ShipmentHandover Restore(HandoverState state)
    {
        //не може бути null
        System.ArgumentNullException.ThrowIfNull(state);
        System.ArgumentNullException.ThrowIfNull(state.FailedAttempts);
        var handover = Open(state.Id, state.Shipment, state.Addressee);

        bool handedOverPartsSet = state.Receiver is not null || state.HandedOverBy is not null || state.Receipt is not null;
        switch (state.Status)
        {
            //чекає рейсу
            case HandoverStatus.AwaitingArrival:
                if (state.CurrentArrival is not null || handedOverPartsSet)
                    throw Broken("відправлення ще не прибуло, а дані прибуття або вручення вже є");
                break;
            //на обєкті
            case HandoverStatus.OnSite:
                if (state.CurrentArrival is null || handedOverPartsSet)
                    throw Broken("відправлення на об'єкті, але прибуття немає або вручення вже записане");
                break;

            //вручено
            case HandoverStatus.HandedOver:
                if (state.CurrentArrival is null || state.Receiver is null
                    || state.HandedOverBy is null || state.Receipt is null)
                    throw Broken("вручення записане не повністю");
                if (state.Receipt.SignedBy != state.Receiver || state.Receipt.SignedAt < state.CurrentArrival.At)
                    throw Broken("розписка не збігається з одержувачем або часом прибуття");
                break;
            default:
                throw Broken("невідомий статус");
        }

        // поля пишемо напряму, повз команди, тому events лишається порожнім
        handover.Status = state.Status;
        handover.CurrentArrival = state.CurrentArrival;
        handover.Receiver = state.Receiver;
        handover.HandedOverBy = state.HandedOverBy;
        handover.Receipt = state.Receipt;
        handover.failedAttempts.AddRange(state.FailedAttempts);
        return handover;
    }

    private static System.InvalidOperationException Broken(string why) =>
        new($"Збережений стан вручення неузгоджений: {why}.");

    public override bool Equals(object? obj) => obj is ShipmentHandover other && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();
}
