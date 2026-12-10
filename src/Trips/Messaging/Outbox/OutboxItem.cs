namespace Trips.Messaging.Outbox;

// запис вихідної скриньки: готове повідомлення і чи підтвердили його
// id і текст не змінюються, скільки б разів ми не надсилали
public sealed record OutboxItem(Guid MessageId, string Json, bool Delivered);
