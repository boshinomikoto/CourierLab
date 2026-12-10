using Handover.Application.Ports;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Messaging.Inbox;

namespace Handover.Infrastructure.Persistence;

// адаптер репозиторію і одиниці роботи над сховищем у пам'яті.
// одна сесія на один прикладний сценарій
public sealed class InMemoryHandoverSession(InMemoryHandoverStore store)
    : IShipmentHandoverRepository, IUnitOfWork
{
    private readonly List<PendingChange> pending = [];
    // квитанції вхідної скриньки, які мають записатися разом зі змінами
    private readonly List<InboxRecord> pendingInbox = [];

    // кожне читання збирає новий екземпляр через Restore, без подій
    public Task<LoadedHandover?> FindAsync(HandoverId id)
    {
        var row = store.Read(id);
        LoadedHandover? loaded = row is { } r
            ? new LoadedHandover(ShipmentHandover.Restore(r.State), r.Revision)
            : null;
        return Task.FromResult(loaded);
    }

    // ревізія 0 означає «такого запису ще немає»
    public void Add(ShipmentHandover handover) => Stage(handover, expectedRevision: 0);

    // знімаємо стан і події зараз: після Stage агрегат сесії вже не цікавить
    public void Stage(ShipmentHandover handover, long expectedRevision)
    {
        ArgumentNullException.ThrowIfNull(handover);
        pending.Add(new PendingChange(handover.ToState(), expectedRevision, handover.Events.ToArray()));
    }

    // ставимо в чергу квитанцію, вона запишеться тільки разом з новим станом
    public void StageInbox(InboxRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        pendingInbox.Add(record);
    }

    public Task SaveChangesAsync()
    {
        try
        {
            store.Commit(pending, pendingInbox);
        }
        finally
        {
            pending.Clear();
            pendingInbox.Clear();
        }
        return Task.CompletedTask;
    }
}
