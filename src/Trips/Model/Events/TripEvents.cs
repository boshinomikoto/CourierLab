namespace Trips.Model.Events;

// машина доїхала до зупинки на об'єкті
// EventId потім стане MessageId повідомлення
public sealed record StopReached(
    Guid EventId,
    Guid StopId,
    Guid TripId,
    Guid HandoverId,
    long Attempt,
    DateTimeOffset At);
