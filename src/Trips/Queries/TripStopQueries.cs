using Trips.ReadModels;

namespace Trips.Queries;

// запити диспетчера до зупинок рейсу
// читають тільки готові рядки, зупинку не відкривають
public sealed class TripStopQueries(StopProjector projector)
{
    // зупинки одного рейсу, можна відфільтрувати за статусом
    public IReadOnlyList<StopRow> ForTrip(Guid tripId, string? status = null) =>
        projector.Rows
            .Where(row => row.TripId == tripId && (status is null || row.Status == status))
            .OrderBy(row => row.HandoverId)
            .ThenBy(row => row.Attempt)
            .ToArray();
}
