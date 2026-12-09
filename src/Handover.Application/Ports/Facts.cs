using Handover.Domain.Model.ValueObjects;

namespace Handover.Application.Ports;

// хто зараз виконує дію
public interface IActorContext
{
    PersonId CurrentPerson { get; }
}

//  чи активна особа і чи має вона роль
public interface IParticipantFacts
{
    Task<bool> CanActAsAsync(PersonId person, HandoverRole role);
}

// годинник, щоб час розписки і спроби ставив сервер, а не клієнт
public interface IClock
{
    DateTimeOffset Now { get; }
}
