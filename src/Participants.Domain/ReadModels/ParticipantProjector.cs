namespace Participants.Domain.ReadModels;

// проєктор довідника учасників
// образ повний, тому новіша ревізія замінює старішу цілком
public sealed class ParticipantProjector
{
    private Dictionary<Guid, ParticipantRow> rows = [];
    private readonly object gate = new();

    // усі рядки, які зараз є в читанні
    public IReadOnlyList<ParticipantRow> Rows
    {
        get { lock (gate) return rows.Values.ToArray(); }
    }

    // застосовуємо образ після зміни учасника
    public void Apply(ParticipantRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Revision < 1)
            throw new ArgumentOutOfRangeException(nameof(row), "Ревізія рахується з одиниці.");

        lock (gate)
        {
            if (rows.TryGetValue(row.ParticipantId, out var old))
            {
                // старіший образ пропускаємо
                if (row.Revision < old.Revision) return;
                if (row.Revision == old.Revision)
                {
                    // та сама ревізія з іншим змістом
                    if (row != old) throw new InvalidDataException("revision_conflict");
                    // точний повтор
                    return;
                }
            }
            rows[row.ParticipantId] = row;
        }
    }

    // перебудова з поточних учасників
    // нове читання збираємо окремо і підміняємо тільки після успіху
    public void Rebuild(IEnumerable<ParticipantRow> current)
    {
        ArgumentNullException.ThrowIfNull(current);
        var next = new ParticipantProjector();
        foreach (var row in current) next.Apply(row);
        lock (gate) rows = next.rows;
    }
}
