namespace Trips.Messaging.Outbox;

// видавець: бере з вихідної скриньки непідтверджені повідомлення і надсилає
// deliver це канал до одержувача, він повертається тільки після підтвердження
public sealed class OutboxPublisher(TripStopStore store, Func<string, Task> deliver)
{
    // надіслати все, що ще не підтверджено, і повернути скільки підтвердили
    public async Task<int> PublishAsync()
    {
        var confirmed = 0;
        foreach (var item in store.Undelivered)
        {
            // той самий id і той самий текст, що записали
            await deliver(item.Json);
            // сюди доходимо тільки якщо одержувач підтвердив
            store.MarkDelivered(item.MessageId);
            confirmed++;
        }
        return confirmed;
    }
}
