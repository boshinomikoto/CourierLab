using Handover.Integration.Contracts;

namespace Handover.Integration.Validation;

public enum ReceiveResult
{
    Accepted,
    Duplicate
}

// журнал отриманих повідомлень у пам'яті
// відрізняє точний повтор від іншого змісту з тим самим MessageId
// після перезапуску все зникає, надійно зберігати будемо в ЛР 6
public sealed class ReceivedArrivals
{
    private readonly Dictionary<Guid, string> messages = [];
    private readonly Dictionary<Guid, long> lastRevision = [];

    public int Count => messages.Count;

    public ReceiveResult Register(string json, DateTimeOffset now)
    {
        var m = ShipmentArrivedContract.Parse(json, now);
        var canonical = ShipmentArrivedContract.Canonical(m);

        // такий id уже був, тоді або повтор, або конфлікт
        if (messages.TryGetValue(m.MessageId, out var known))
            return known == canonical
                ? ReceiveResult.Duplicate
                : throw new InvalidDataException("message_conflict");

        // нове повідомлення має йти наступною ревізією
        lastRevision.TryGetValue(m.HandoverId, out var last);
        if (m.Revision != last + 1)
            throw new InvalidDataException("revision_gap_or_stale");

        messages.Add(m.MessageId, canonical);
        lastRevision[m.HandoverId] = m.Revision;
        return ReceiveResult.Accepted;
    }
}
