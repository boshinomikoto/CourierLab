using Handover.Application.ReadModels;

namespace Handover.Application.Queries;

// запити диспетчера до списку вручень
// тільки читають готові рядки, агрегат не відкривають і нічого не змінюють
public sealed class HandoverQueries(HandoverProjector projector)
{
    // список вручень, можна відфільтрувати за статусом
    public IReadOnlyList<HandoverRow> List(string? status = null) =>
        projector.Rows
            .Where(row => status is null || row.Status == status)
            .OrderBy(row => row.HandoverId)
            .ToArray();

    // один рядок за id, якщо його ще немає в читанні то null
    public HandoverRow? Find(Guid handoverId) =>
        projector.Rows.SingleOrDefault(row => row.HandoverId == handoverId);
}
