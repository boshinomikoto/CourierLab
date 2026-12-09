using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;

namespace Handover.Application.Ports;

public sealed record LoadedHandover(ShipmentHandover Aggregate, long Revision);

// репозиторій тільки для кореня агрегату. він нічого не зберігає сам,
// а лише ставить зміни в чергу до фіксації
public interface IShipmentHandoverRepository
{
    Task<LoadedHandover?> FindAsync(HandoverId id);

    // нове вручення, у сховищі його ще немає
    void Add(ShipmentHandover handover);

    // змінене вручення. expectedRevision це ревізія, яку ми прочитали
    void Stage(ShipmentHandover handover, long expectedRevision);
}

// точка фіксації. або все поставлене в чергу записується разом, або нічого
public interface IUnitOfWork
{
    Task SaveChangesAsync();
}

// хтось змінив вручення між нашим читанням і фіксацією
public sealed class ConcurrencyConflictException(HandoverId id, long expected, long actual)
    : Exception($"Вручення {id.Value} вже змінено: очікували ревізію {expected}, у сховищі {actual}.");

// вручення з таким id немає
public sealed class HandoverNotFoundException(HandoverId id)
    : Exception($"Вручення {id.Value} не знайдено.");
