using Handover.Application.Ports;
using Handover.Domain.Model.Events;
using Handover.Domain.Model.State;
using Handover.Domain.Model.ValueObjects;

namespace Handover.Infrastructure.Persistence;

// база даних у пам'яті
// і журнал подій, які вже можна передавати іншим контекстам.
// одна на процес, її ділять між собою сесії
public sealed class InMemoryHandoverStore
{
    private readonly Dictionary<HandoverId, (HandoverState State, long Revision)> rows = [];
    private readonly List<HandoverEvent> published = [];
    private readonly object gate = new();

    public IReadOnlyList<HandoverEvent> Published
    {
        get { lock (gate) return published.ToArray(); }
    }

    public (HandoverState State, long Revision)? Read(HandoverId id)
    {
        lock (gate) return rows.TryGetValue(id, out var row) ? row : null;
    }

    // записуємо всі зміни сесії разом. спочатку звіряємо всі ревізії,
    // і тільки якщо збіглися всі, пишемо стани і додаємо події
    internal void Commit(IReadOnlyList<PendingChange> changes)
    {
        lock (gate)
        {
            foreach (var change in changes)
            {
                long actual = rows.TryGetValue(change.State.Id, out var row) ? row.Revision : 0;
                if (actual != change.ExpectedRevision)
                    throw new ConcurrencyConflictException(
                        change.State.Id, change.ExpectedRevision, actual);
            }

            foreach (var change in changes)
            {
                rows[change.State.Id] = (change.State, change.ExpectedRevision + 1);
                published.AddRange(change.Events);
            }
        }
    }
}

// одна поставлена в чергу зміна: новий стан, очікувана ревізія і події
internal sealed record PendingChange(
    HandoverState State, long ExpectedRevision, IReadOnlyList<HandoverEvent> Events);
