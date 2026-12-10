namespace Handover.Integration.Contracts;

// повідомлення про прибуття так, як його бачить вручення
// required означає що кожне поле має бути в JSON
public sealed record ShipmentArrivedV1
{
    public required Guid MessageId { get; init; }
    public required int Version { get; init; }
    public required Guid CorrelationId { get; init; }
    public required Guid HandoverId { get; init; }
    public required Guid TripId { get; init; }
    public required long Revision { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
    public required string StateCode { get; init; }
}
