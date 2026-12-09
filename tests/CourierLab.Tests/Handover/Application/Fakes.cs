using Handover.Application.Ports;
using Handover.Domain.Model.ValueObjects;

namespace CourierLab.Tests.Handover.Application;

// годинник, який завжди показує один і той самий час
internal sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now { get; } = now;
}

// хто увійшов у систему в тесті
internal sealed class FixedActor(PersonId person) : IActorContext
{
    public PersonId CurrentPerson { get; } = person;
}

// замість контексту yчасники просто таблиця, хто яку роль має
internal sealed class FakeParticipants : IParticipantFacts
{
    private readonly HashSet<(PersonId, HandoverRole)> roles = [];

    public FakeParticipants Grant(PersonId person, HandoverRole role)
    {
        roles.Add((person, role));
        return this;
    }

    public Task<bool> CanActAsAsync(PersonId person, HandoverRole role) =>
        Task.FromResult(roles.Contains((person, role)));
}

// одиниця роботи, у якої впала база в момент фіксації
internal sealed class BrokenUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync() => throw new IOException("Сховище недоступне.");
}
