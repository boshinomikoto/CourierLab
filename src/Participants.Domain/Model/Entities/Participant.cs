using Participants.Domain.Model.Events;
using Participants.Domain.Model.ValueObjects;

namespace Participants.Domain.Model.Entities;

// корінь агрегату «Учасник».
// тут вирішується, хто зареєстрований і в якій ролі може діяти:
// подавати заявки, приймати, возити, вручати чи отримувати
public sealed class Participant
{
    private readonly System.Collections.Generic.HashSet<ParticipantRole> roles = [];
    private readonly System.Collections.Generic.List<ParticipantEvent> events = [];

    public ParticipantId Id { get; }
    public FullName Name { get; }
    public ParticipantStatus Status { get; private set; }

    public System.Collections.Generic.IReadOnlyCollection<ParticipantRole> Roles => roles;
    public System.Collections.Generic.IReadOnlyList<ParticipantEvent> Events => events.AsReadOnly();

    private Participant(ParticipantId id, FullName name, System.Collections.Generic.IEnumerable<ParticipantRole> initialRoles)
    {
        Id = id;
        Name = name;
        Status = ParticipantStatus.Active;
        roles.UnionWith(initialRoles);
    }

    // реєструємо учасника. без ролі він у процесі нічого не може,
    // тому без ролей не реєструємо
    public static Participant Register(ParticipantId id, FullName name, params ParticipantRole[] initialRoles)
    {
        System.ArgumentNullException.ThrowIfNull(id);
        System.ArgumentNullException.ThrowIfNull(name);
        System.ArgumentNullException.ThrowIfNull(initialRoles);
        if (initialRoles.Length == 0)
            throw new System.ArgumentException("Учасника не можна зареєструвати без ролі.", nameof(initialRoles));
        foreach (var role in initialRoles)
            if (!System.Enum.IsDefined(role))
                throw new System.ArgumentException("Невідома роль учасника.", nameof(initialRoles));

        var participant = new Participant(id, name, initialRoles);
        participant.events.Add(new ParticipantRegistered(id, name, participant.roles.Order().ToArray()));
        return participant;
    }

    // даємо ще одну роль, але тільки активному учаснику
    public void GrantRole(ParticipantRole role)
    {
        if (!System.Enum.IsDefined(role))
            throw new System.ArgumentException("Невідома роль учасника.", nameof(role));
        if (Status != ParticipantStatus.Active)
            throw new System.InvalidOperationException("Деактивованому учаснику не можна надати роль.");
        if (roles.Contains(role))
            throw new System.InvalidOperationException("Учасник уже має цю роль.");

        roles.Add(role);
        events.Add(new RoleGranted(Id, role));
    }

    // деактивуємо: після цього жодна роль уже не працює
    public void Deactivate()
    {
        if (Status != ParticipantStatus.Active)
            throw new System.InvalidOperationException("Учасника вже деактивовано.");

        Status = ParticipantStatus.Deactivated;
        events.Add(new ParticipantDeactivated(Id));
    }

    // чи може учасник прямо зараз діяти в цій ролі
    public bool CanActAs(ParticipantRole role) =>
        Status == ParticipantStatus.Active && roles.Contains(role);

    public override bool Equals(object? obj) => obj is Participant other && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();
}
