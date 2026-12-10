using System.Text.Json;
using System.Text.Json.Serialization;
using Handover.Integration.Contracts;

namespace Handover.Integration.Validation;

// перевірка повідомлення про прибуття
// нічого не змінює, або віддає перевірене повідомлення, або кидає JsonException
public static class ShipmentArrivedContract
{
    private static readonly string[] Fields =
    [
        "MessageId", "Version", "CorrelationId", "HandoverId",
        "TripId", "Revision", "OccurredAtUtc", "StateCode"
    ];

    // зайве поле теж помилка
    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static ShipmentArrivedV1 Parse(string json, DateTimeOffset now)
    {
        // спочатку кожне поле має бути рівно один раз і не null
        // інакше відсутній Guid тихо став би порожнім
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("object_required");

        var names = root.EnumerateObject().Select(p => p.Name).ToArray();
        if (names.Length != Fields.Length || names.Distinct().Count() != names.Length)
            throw new JsonException("required_field");
        foreach (var field in Fields)
            if (!root.TryGetProperty(field, out var value) || value.ValueKind == JsonValueKind.Null)
                throw new JsonException("required_field");

        // тепер типи, неправильний тип теж дасть JsonException
        var m = JsonSerializer.Deserialize<ShipmentArrivedV1>(json, Options)
            ?? throw new JsonException("required_field");

        // і значення: версія, код, id, кореляція, ревізія, час
        if (m.Version != 1)
            throw new JsonException("unknown_version");
        if (m.StateCode != "ARRIVED")
            throw new JsonException("unknown_state");
        if (m.MessageId == Guid.Empty || m.HandoverId == Guid.Empty || m.TripId == Guid.Empty)
            throw new JsonException("empty_id");
        if (m.CorrelationId != m.HandoverId)
            throw new JsonException("correlation_mismatch");
        if (m.Revision < 1)
            throw new JsonException("invalid_revision");
        if (m.OccurredAtUtc == default || m.OccurredAtUtc > now)
            throw new JsonException("invalid_time");

        // приводимо час до UTC, щоб той самий момент виглядав однаково
        return m with { OccurredAtUtc = m.OccurredAtUtc.ToUniversalTime() };
    }

    // усі поля одним рядком, щоб порівнювати повтори
    public static string Canonical(ShipmentArrivedV1 m) => JsonSerializer.Serialize(m);
}
