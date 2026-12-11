using Participants.Domain.ReadModels;

namespace Participants.Domain.Queries;

// запити до довідника учасників
// це лише список для показу. чи може людина діяти в ролі, вирішує Participant.CanActAs
public sealed class ParticipantQueries(ParticipantProjector projector)
{
    // учасники з потрібною роллю, можна відфільтрувати за статусом
    public IReadOnlyList<ParticipantRow> WithRole(string role, string? status = null) =>
        projector.Rows
            .Where(row => row.Roles.Split(',').Contains(role) && (status is null || row.Status == status))
            .OrderBy(row => row.Name)
            .ToArray();

    // один рядок за id, якщо його ще немає в читанні то null
    public ParticipantRow? Find(Guid participantId) =>
        projector.Rows.SingleOrDefault(row => row.ParticipantId == participantId);
}
