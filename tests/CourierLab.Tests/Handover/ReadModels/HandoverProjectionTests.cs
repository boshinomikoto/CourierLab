using CourierLab.Tests.Handover.Domain;
using Handover.Application.Queries;
using Handover.Application.ReadModels;
using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Handover.Infrastructure.Persistence;
using Xunit;

namespace CourierLab.Tests.Handover.ReadModels;

// перевірка списку вручень, лр 7
// команди йдуть через агрегат і сховище з лр 4, а список оновлюється окремо
public sealed class HandoverProjectionTests
{
    private readonly InMemoryHandoverStore store = new();
    private readonly HandoverProjector projector = new();
    private readonly HandoverQueries queries;

    public HandoverProjectionTests() => queries = new HandoverQueries(projector);

    // нове вручення через сесію, як у сервісі
    private async Task<HandoverId> OpenAsync()
    {
        var handover = Fixture.Awaiting();
        var session = new InMemoryHandoverSession(store);
        session.Add(handover);
        await session.SaveChangesAsync();
        return handover.Id;
    }

    // команда: читаємо актуальний агрегат, змінюємо, фіксуємо з очікуваною ревізією
    private async Task ChangeAsync(HandoverId id, Action<ShipmentHandover> command)
    {
        var session = new InMemoryHandoverSession(store);
        var loaded = await session.FindAsync(id);
        command(loaded!.Aggregate);
        session.Stage(loaded.Aggregate, loaded.Revision);
        await session.SaveChangesAsync();
    }

    // повний образ із того, що зараз зафіксовано у сховищі
    private HandoverRow Image(HandoverId id)
    {
        var (state, revision) = store.Read(id)!.Value;
        return HandoverRow.From(state, revision);
    }

    [Fact]
    public async Task List_FollowsCommands_AndLagsUntilImageApplied()
    {
        var id = await OpenAsync();
        projector.Apply(Image(id));
        Assert.Equal("AwaitingArrival", queries.Find(id.Value)!.Status);

        // агрегат уже на об'єкті, а список ще ні, бо образ не передали
        await ChangeAsync(id, h => h.RegisterArrival(new Arrival(Fixture.FirstTrip, Fixture.ArrivalTime)));
        Assert.Equal(HandoverStatus.OnSite, store.Read(id)!.Value.State.Status);
        Assert.Equal("AwaitingArrival", queries.Find(id.Value)!.Status);
        Assert.Equal(1, queries.Find(id.Value)!.Revision);

        // передали образ, список наздогнав
        projector.Apply(Image(id));
        Assert.Equal("OnSite", queries.Find(id.Value)!.Status);

        // невдала спроба, потім новий рейс і вручення
        await ChangeAsync(id, h => h.RecordFailedAttempt(Fixture.Courier, FailureReason.RecipientAbsent, Fixture.ArrivalTime.AddMinutes(5)));
        projector.Apply(Image(id));
        await ChangeAsync(id, h => h.RegisterArrival(new Arrival(Fixture.NextTrip, Fixture.ArrivalTime.AddHours(1))));
        await ChangeAsync(id, h => h.HandOver(Fixture.Courier, Fixture.AddresseeRecipient,
            new Receipt(Fixture.Addressee, Fixture.ArrivalTime.AddHours(1).AddMinutes(10))));
        projector.Apply(Image(id));

        var row = Assert.Single(queries.List("HandedOver"));
        Assert.Equal(5, row.Revision);
        Assert.Equal(1, row.FailedAttempts);
        Assert.Equal(Fixture.Addressee.Value, row.ReceiverId);
    }

    [Fact]
    public async Task Apply_SkipsDuplicateAndStale_RejectsConflict()
    {
        var id = await OpenAsync();
        var first = Image(id);
        await ChangeAsync(id, h => h.RegisterArrival(new Arrival(Fixture.FirstTrip, Fixture.ArrivalTime)));
        var second = Image(id);

        projector.Apply(second);
        // точний повтор нічого не додає
        projector.Apply(second);
        // старіший образ прийшов пізно, його пропускаємо
        projector.Apply(first);

        var row = Assert.Single(queries.List());
        Assert.Equal(second, row);

        // та сама ревізія, а статус інший
        var error = Assert.Throws<InvalidDataException>(() => projector.Apply(second with { Status = "HandedOver" }));
        Assert.Equal("revision_conflict", error.Message);
        Assert.Equal(second, queries.Find(id.Value));
    }

    [Fact]
    public async Task Rebuild_FromStoreSnapshots_ReplacesOnlyAfterSuccess()
    {
        var a = await OpenAsync();
        var b = await OpenAsync();
        await ChangeAsync(b, h => h.RegisterArrival(new Arrival(Fixture.FirstTrip, Fixture.ArrivalTime)));

        // у читанні застарілі дані, а про b взагалі нічого
        projector.Apply(HandoverRow.From(store.Read(a)!.Value.State, 1));

        // записи на час перебудови не йдуть, читаємо поточні знімки
        projector.Rebuild([Image(a), Image(b)]);
        Assert.Equal(2, queries.List().Count);
        Assert.Equal(Image(b), queries.Find(b.Value));

        // зламаний набір: перебудова падає, старе читання лишається
        var before = queries.List();
        Assert.Throws<InvalidDataException>(() =>
            projector.Rebuild([Image(a), Image(a) with { Status = "OnSite" }]));
        Assert.Equal(before, queries.List());

        // перебудова не чіпає первинні дані
        Assert.Equal(2, store.Read(b)!.Value.Revision);
    }
}
