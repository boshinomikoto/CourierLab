using CourierLab.Tests.Handover.Domain;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Persistence;
using Xunit;

namespace CourierLab.Tests.Handover.Integration;

public sealed class InMemoryPersistenceTests
{
    private readonly InMemoryHandoverStore store = new();

    // зберігаємо агрегат через окрему сесію, як це зробив би сервіс
    private async Task SaveNewAsync(ShipmentHandover handover)
    {
        var session = new InMemoryHandoverSession(store);
        session.Add(handover);
        await session.SaveChangesAsync();
    }

    [Fact]
    public async Task Restore_GivesAnotherInstanceWithSameStateAndNoEvents()
    {
        var original = Fixture.Awaiting();
        original.RegisterArrival(new Arrival(Fixture.FirstTrip, Fixture.ArrivalTime));
        original.RecordFailedAttempt(Fixture.Courier, FailureReason.RecipientAbsent, Fixture.ArrivalTime.AddMinutes(5));
        await SaveNewAsync(original);

        var loaded = await new InMemoryHandoverSession(store).FindAsync(original.Id);

        Assert.NotNull(loaded);
        var restored = loaded!.Aggregate;
        Assert.NotSame(original, restored);
        Assert.Equal(1, loaded.Revision);
        Assert.Equal(original.Status, restored.Status);
        Assert.Equal(original.FailedAttempts, restored.FailedAttempts);
        Assert.Empty(restored.Events);

        // з відновленим агрегатом можна працювати далі
        restored.RegisterArrival(new Arrival(Fixture.NextTrip, Fixture.ArrivalTime.AddHours(1)));
        Assert.Equal(HandoverStatus.OnSite, restored.Status);
        Assert.Single(restored.Events);
    }
}
