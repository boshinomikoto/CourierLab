namespace Trips.ReadModels;

// проєктор зупинок: тримає готові рядки для списку рейсу
// образ повний, тому новіша ревізія замінює старішу цілком
public sealed class StopProjector
{
    private Dictionary<Guid, StopRow> rows = [];
    private readonly object gate = new();

    // усі рядки, які зараз є в читанні
    public IReadOnlyList<StopRow> Rows
    {
        get { lock (gate) return rows.Values.ToArray(); }
    }

    // застосовуємо образ після того, як зупинку зберегли
    public void Apply(StopRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Revision < 1)
            throw new ArgumentOutOfRangeException(nameof(row), "Ревізія рахується з одиниці.");

        lock (gate)
        {
            if (rows.TryGetValue(row.StopId, out var old))
            {
                // прийшов старіший образ, пропускаємо
                if (row.Revision < old.Revision) return;
                if (row.Revision == old.Revision)
                {
                    // та сама ревізія, але інший зміст
                    if (row != old) throw new InvalidDataException("revision_conflict");
                    // точний повтор
                    return;
                }
            }
            rows[row.StopId] = row;
        }
    }

    // перебудова з поточних зупинок
    // нове читання збираємо окремо і підміняємо тільки після успіху
    public void Rebuild(IEnumerable<StopRow> current)
    {
        ArgumentNullException.ThrowIfNull(current);
        var next = new StopProjector();
        foreach (var row in current) next.Apply(row);
        lock (gate) rows = next.rows;
    }
}
