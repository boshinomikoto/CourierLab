using Participants.Domain.Model.Entities;

namespace Participants.Domain.ReadModels;

// рядок довідника учасників для диспетчера, лр 7
// поля беремо з агрегату Participant, ревізію передає той, хто зафіксував зміну
// ролі зберігаємо одним рядком у сталому порядку, щоб образи можна було порівнювати
public sealed record ParticipantRow(
    Guid ParticipantId,
    long Revision,
    string Name,
    string Status,
    string Roles)
{
    // повний образ рядка з поточного учасника
    public static ParticipantRow From(Participant participant, long revision)
    {
        ArgumentNullException.ThrowIfNull(participant);
        return new(
            participant.Id.Value,
            revision,
            participant.Name.Value,
            participant.Status.ToString(),
            string.Join(",", participant.Roles.Order()));
    }
}
