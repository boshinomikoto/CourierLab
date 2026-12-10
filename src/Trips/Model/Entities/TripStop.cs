using Trips.Model.Events;

namespace Trips.Model.Entities;

public enum StopStatus
{
    Planned,
    Arrived
}

// зупинка рейсу на об'єкті, куди везуть відправлення
// HandoverId це вручення, до якого воно їде
// Attempt це котрий раз його сюди везуть
public sealed class TripStop
{
    private readonly List<StopReached> events = [];

    public Guid Id { get; }
    public Guid TripId { get; }
    public Guid HandoverId { get; }
    public long Attempt { get; }
    public StopStatus Status { get; private set; }
    public IReadOnlyList<StopReached> Events => events.AsReadOnly();

    private TripStop(Guid id, Guid tripId, Guid handoverId, long attempt)
    {
        Id = id;
        TripId = tripId;
        HandoverId = handoverId;
        Attempt = attempt;
        Status = StopStatus.Planned;
    }

    // плануємо зупинку, спроби рахуємо з одиниці
    public static TripStop Plan(Guid id, Guid tripId, Guid handoverId, long attempt)
    {
        if (id == Guid.Empty || tripId == Guid.Empty || handoverId == Guid.Empty)
            throw new ArgumentException("Ідентифікатори зупинки, рейсу і вручення мають бути вказані.");
        if (attempt < 1)
            throw new ArgumentOutOfRangeException(nameof(attempt), "Спроба рахується з одиниці.");

        return new TripStop(id, tripId, handoverId, attempt);
    }

    // машина приїхала, двічі на ту саму зупинку не можна
    public void Arrive(DateTimeOffset at)
    {
        if (Status != StopStatus.Planned)
            throw new InvalidOperationException("Рейс уже прибув на цю зупинку.");
        if (at == default)
            throw new ArgumentException("Час прибуття має бути вказаний.", nameof(at));

        Status = StopStatus.Arrived;
        events.Add(new StopReached(Guid.NewGuid(), Id, TripId, HandoverId, Attempt, at));
    }
}
