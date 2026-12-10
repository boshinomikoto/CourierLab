using Handover.Application.Ports;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.State;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Messaging.Inbox;

namespace Handover.Infrastructure.Persistence;

// база даних у пам'яті
// і журнал подій, які вже можна передавати іншим контекстам.
// одна на процес, її ділять між собою сесії
public sealed class InMemoryHandoverStore
{
    private readonly Dictionary<HandoverId, (HandoverState State, long Revision)> rows = [];
    private readonly List<HandoverEvent> published = [];
    // вхідна скринька: які повідомлення вже оброблені, лр 6
    private readonly Dictionary<Guid, InboxRecord> inbox = [];
    private readonly object gate = new();

    public IReadOnlyList<HandoverEvent> Published
    {
        get { lock (gate) return published.ToArray(); }
    }

    public (HandoverState State, long Revision)? Read(HandoverId id)
    {
        lock (gate) return rows.TryGetValue(id, out var row) ? row : null;
    }

    // скільки повідомлень уже оброблено
    public int InboxCount
    {
        get { lock (gate) return inbox.Count; }
    }

    // шукаємо оброблене повідомлення за id
    public InboxRecord? FindInbox(Guid messageId)
    {
        lock (gate) return inbox.TryGetValue(messageId, out var record) ? record : null;
    }

    // остання прийнята ревізія для вручення, якщо нічого не було то 0
    public long LastInboxRevision(Guid handoverId)
    {
        lock (gate)
            return inbox.Values.Where(r => r.HandoverId == handoverId)
                .Select(r => r.Revision).DefaultIfEmpty(0).Max();
    }

    // записуємо всі зміни сесії разом. спочатку звіряємо всі ревізії,
    // і тільки якщо збіглися всі, пишемо стани і додаємо події
    // в лр 6 разом зі станом пишемо і квитанції вхідної скриньки
    internal void Commit(IReadOnlyList<PendingChange> changes, IReadOnlyList<InboxRecord>? received = null)
    {
        received ??= [];
        lock (gate)
        {
            foreach (var change in changes)
            {
                long actual = rows.TryGetValue(change.State.Id, out var row) ? row.Revision : 0;
                if (actual != change.ExpectedRevision)
                    throw new ConcurrencyConflictException(
                        change.State.Id, change.ExpectedRevision, actual);
            }

            // якщо поки ми працювали, це повідомлення вже хтось обробив, теж нічого не пишемо
            foreach (var record in received)
                if (inbox.ContainsKey(record.MessageId))
                    throw new InvalidDataException("message_already_processed");

            foreach (var change in changes)
            {
                rows[change.State.Id] = (change.State, change.ExpectedRevision + 1);
                published.AddRange(change.Events);
            }
            foreach (var record in received)
                inbox[record.MessageId] = record;
        }
    }
}

// одна поставлена в чергу зміна: новий стан, очікувана ревізія і події
internal sealed record PendingChange(
    HandoverState State, long ExpectedRevision, IReadOnlyList<HandoverEvent> Events);
