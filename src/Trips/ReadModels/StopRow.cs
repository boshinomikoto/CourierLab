using Trips.Model.Entities;

namespace Trips.ReadModels;

// рядок списку зупинок рейсу для диспетчера, лр 7
// поля беремо із зупинки TripStop, ревізію передає той, хто зафіксував зміну
public sealed record StopRow(
    Guid StopId,
    long Revision,
    Guid TripId,
    Guid HandoverId,
    long Attempt,
    string Status)
{
    // повний образ рядка з поточної зупинки
    public static StopRow From(TripStop stop, long revision)
    {
        ArgumentNullException.ThrowIfNull(stop);
        return new(stop.Id, revision, stop.TripId, stop.HandoverId, stop.Attempt, stop.Status.ToString());
    }
}
