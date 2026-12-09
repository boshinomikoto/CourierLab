using Participants.Domain.Model.ValueObjects;

namespace Participants.Domain.Model.Events;

// спільний предок усіх подій «Учасників»
public abstract record ParticipantEvent(ParticipantId ParticipantId);

// зареєстрували з початковими ролями
public sealed record ParticipantRegistered(
    ParticipantId ParticipantId,
    FullName Name,
    System.Collections.Generic.IReadOnlyList<ParticipantRole> Roles)
    : ParticipantEvent(ParticipantId);

// дали ще одну роль
public sealed record RoleGranted(ParticipantId ParticipantId, ParticipantRole Role)
    : ParticipantEvent(ParticipantId);

// деактивували, більше ні в якій ролі не діє
public sealed record ParticipantDeactivated(ParticipantId ParticipantId)
    : ParticipantEvent(ParticipantId);
