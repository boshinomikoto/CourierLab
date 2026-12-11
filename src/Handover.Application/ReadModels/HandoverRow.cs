using Handover.Domain.Model.State;

namespace Handover.Application.ReadModels;

// рядок списку вручень для диспетчера, лр 7
// тільки дані для показу, ніяких рішень тут немає
// усі поля беремо зі знімка HandoverState, ревізію зі сховища після фіксації
public sealed record HandoverRow(
    Guid HandoverId,
    long Revision,
    string Status,
    Guid ShipmentId,
    Guid AddresseeId,
    int FailedAttempts,
    Guid? ReceiverId)
{
    // повний образ рядка з поточного стану
    public static HandoverRow From(HandoverState state, long revision) => new(
        state.Id.Value,
        revision,
        state.Status.ToString(),
        state.Shipment.Value,
        state.Addressee.Value,
        state.FailedAttempts.Count,
        state.Receiver?.Value);
}
