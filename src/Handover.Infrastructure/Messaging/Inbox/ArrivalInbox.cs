using Handover.Application.Ports;
using Handover.Application.Services;
using Handover.Infrastructure.Persistence;
using Handover.Integration.Contracts;
using Handover.Integration.Translation;
using Handover.Integration.Validation;

namespace Handover.Infrastructure.Messaging.Inbox;

// обробник вхідних повідомлень про прибуття
// новий, повтор чи конфлікт вирішуємо тут, а прибуття застосовує сервіс
// serviceFor збирає сервіс для сесії, це робить корінь композиції
public sealed class ArrivalInbox(
    InMemoryHandoverStore store,
    IClock clock,
    Func<InMemoryHandoverSession, HandoverService> serviceFor)
{
    public async Task<InboxResult> HandleAsync(string json)
    {
        // перевіряємо контракт з лр 5
        var message = ShipmentArrivedContract.Parse(json, clock.Now);
        var canonical = ShipmentArrivedContract.Canonical(message);

        // такий id уже оброблений?
        if (store.FindInbox(message.MessageId) is { } known)
            return known.Canonical == canonical
                // той самий зміст, другого ефекту не буде
                ? InboxResult.Duplicate
                // інший зміст під тим самим id
                : throw new InvalidDataException("message_conflict");

        // ревізія має йти по порядку
        if (message.Revision != store.LastInboxRevision(message.HandoverId) + 1)
            throw new InvalidDataException("revision_gap_or_stale");

        // нова сесія на кожне повідомлення, щоб не тягнути старі зміни
        var session = new InMemoryHandoverSession(store);
        // квитанцію ставимо в ту саму сесію, що й нове вручення
        session.StageInbox(new InboxRecord(message.MessageId, message.HandoverId, message.Revision, canonical));

        // сервіс застосує прибуття і зафіксує все разом
        // якщо агрегат відмовить або впаде запис, не запишеться ні стан, ні квитанція
        await serviceFor(session).ApplyArrivalAsync<ShipmentArrivedV1>(json,
            (_, _) => message,
            ArrivalTranslator.ToHandoverId,
            ArrivalTranslator.ToArrival);

        return InboxResult.Applied;
    }
}
