namespace Handover.Application.ReadModels;

// проєктор: тримає готові рядки списку вручень
// приходить повний образ, тому новіша ревізія просто замінює старішу
public sealed class HandoverProjector
{
    private Dictionary<Guid, HandoverRow> rows = [];
    private readonly object gate = new();

    // усі рядки, які зараз є в читанні
    public IReadOnlyList<HandoverRow> Rows
    {
        get { lock (gate) return rows.Values.ToArray(); }
    }

    // застосовуємо образ після фіксації команди
    public void Apply(HandoverRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Revision < 1)
            throw new ArgumentOutOfRangeException(nameof(row), "Ревізія рахується з одиниці.");

        lock (gate)
        {
            if (rows.TryGetValue(row.HandoverId, out var old))
            {
                // старіший образ пропускаємо, у нас уже є новіший
                if (row.Revision < old.Revision) return;
                if (row.Revision == old.Revision)
                {
                    // та сама ревізія з іншим змістом, так бути не може
                    if (row != old) throw new InvalidDataException("revision_conflict");
                    // точний повтор, нічого не міняємо
                    return;
                }
            }
            rows[row.HandoverId] = row;
        }
    }

    // перебудова з поточних знімків сховища
    // спочатку збираємо нове читання, і тільки якщо все вдалось, підміняємо старе
    public void Rebuild(IEnumerable<HandoverRow> current)
    {
        ArgumentNullException.ThrowIfNull(current);
        var next = new HandoverProjector();
        foreach (var row in current) next.Apply(row);
        lock (gate) rows = next.rows;
    }
}
