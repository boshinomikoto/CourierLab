using Handover.Application.Ports;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;

namespace Handover.Application.Services;

// прикладний сервіс контексту Вручення. правил тут немає
// він збирає довірені факти, викликає агрегат і фіксує результат
public sealed class HandoverService(
    IShipmentHandoverRepository handovers,
    IUnitOfWork unitOfWork,
    IActorContext actor,
    IParticipantFacts participants,
    IClock clock)
{
    // приймання прийняло відправлення, відкриваємо вручення
    public async Task<HandoverId> OpenAsync(ShipmentId shipment, PersonId addressee)
    {
        var handover = ShipmentHandover.Open(HandoverId.New(), shipment, addressee);
        handovers.Add(handover);
        await unitOfWork.SaveChangesAsync();
        return handover.Id;
    }

    // рейси повідомили про прибуття на об'єкт
    public Task RegisterArrivalAsync(HandoverId id, TripId trip) =>
        ExecuteAsync(id, h => h.RegisterArrival(new Arrival(trip, clock.Now)));

    // рейси прислали JSON про прибуття
    // сервіс не знає тип повідомлення, перевірку і переклад передають ззовні
    // фіксуємо як і раніше тільки після успішної команди
    public async Task ApplyArrivalAsync<TMessage>(
        string json,
        Func<string, DateTimeOffset, TMessage> parse,
        Func<TMessage, HandoverId> handoverId,
        Func<TMessage, Arrival> toArrival)
    {
        var message = parse(json, clock.Now);
        await ExecuteAsync(handoverId(message), h => h.RegisterArrival(toArrival(message)));
    }

    // поточний учасник вручає відправлення одержувачу під розписку
    public async Task HandOverAsync(HandoverId id, PersonId recipient, Authorization? authorization = null)
    {
        var courier = await ConfirmAsync(actor.CurrentPerson, HandoverRole.Courier);
        var receiver = await ConfirmAsync(recipient, HandoverRole.Recipient);
        var receipt = new Receipt(recipient, clock.Now);

        await ExecuteAsync(id, h => h.HandOver(courier, receiver, receipt, authorization));
    }

    // поточний учасник записує, що вручити не вийшло
    public async Task RecordFailedAttemptAsync(HandoverId id, FailureReason reason)
    {
        var courier = await ConfirmAsync(actor.CurrentPerson, HandoverRole.Courier);
        await ExecuteAsync(id, h => h.RecordFailedAttempt(courier, reason, clock.Now));
    }

    // спільний шлях прочитали, виконали команду агрегату, поставили в чергу, зафіксували.
    // якщо агрегат відмовив, виняток вилітає до Stage і нічого не фіксується
    private async Task ExecuteAsync(HandoverId id, Action<ShipmentHandover> command)
    {
        var loaded = await handovers.FindAsync(id) ?? throw new HandoverNotFoundException(id);

        command(loaded.Aggregate);

        handovers.Stage(loaded.Aggregate, loaded.Revision);
        await unitOfWork.SaveChangesAsync();
    }

    // роль підтверджує yчасники. якщо особа неактивна або ролі не має,
    // до агрегату справа не доходить
    private async Task<Actor> ConfirmAsync(PersonId person, HandoverRole role)
    {
        if (!await participants.CanActAsAsync(person, role))
            throw new UnauthorizedAccessException(
                $"«Учасники» не підтвердили роль {role} для особи {person.Value}.");

        return new Actor(person, role);
    }
}
