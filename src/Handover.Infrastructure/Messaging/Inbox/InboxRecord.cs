namespace Handover.Infrastructure.Messaging.Inbox;

// квитанція вхідної скриньки: це повідомлення вже оброблене
// зберігаємо повний зміст, щоб відрізнити повтор від конфлікту
public sealed record InboxRecord(
    Guid MessageId,
    Guid HandoverId,
    long Revision,
    string Canonical);

// чим закінчилась обробка
public enum InboxResult
{
    // нове повідомлення, ефект записано
    Applied,
    // таке вже було, ефекту немає, просто підтверджуємо
    Duplicate
}
