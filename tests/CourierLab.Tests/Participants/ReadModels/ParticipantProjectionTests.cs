using Participants.Domain.Model.Entities;
using Participants.Domain.Model.ValueObjects;
using Participants.Domain.Queries;
using Participants.Domain.ReadModels;
using Xunit;

namespace CourierLab.Tests.Participants.ReadModels;

// перевірка довідника учасників, лр 7
// ревізії задаємо явно: кожна команда над учасником дає наступну
public sealed class ParticipantProjectionTests
{
    private readonly ParticipantProjector projector = new();
    private readonly ParticipantQueries queries;

    public ParticipantProjectionTests() => queries = new ParticipantQueries(projector);

    private static Participant Courier(string name) =>
        Participant.Register(ParticipantId.New(), new FullName(name), ParticipantRole.Courier);

    [Fact]
    public void List_FollowsCommands_AndLagsUntilImageApplied()
    {
        var courier = Courier("Петренко Іван");
        projector.Apply(ParticipantRow.From(courier, 1));
        Assert.Single(queries.WithRole("Courier", "Active"));

        // роль надали в агрегаті, а довідник ще про неї не знає
        courier.GrantRole(ParticipantRole.Recipient);
        Assert.True(courier.CanActAs(ParticipantRole.Recipient));
        Assert.Empty(queries.WithRole("Recipient"));

        projector.Apply(ParticipantRow.From(courier, 2));
        Assert.Equal("Courier,Recipient", queries.Find(courier.Id.Value)!.Roles);

        // деактивували: у списку активних кур'єрів його більше немає
        courier.Deactivate();
        projector.Apply(ParticipantRow.From(courier, 3));
        Assert.Empty(queries.WithRole("Courier", "Active"));
        Assert.Single(queries.WithRole("Courier", "Deactivated"));
    }

    [Fact]
    public void Apply_SkipsDuplicateAndStale_RejectsConflict()
    {
        var courier = Courier("Петренко Іван");
        var first = ParticipantRow.From(courier, 1);
        courier.Deactivate();
        var second = ParticipantRow.From(courier, 2);

        projector.Apply(second);
        projector.Apply(second);
        projector.Apply(first);
        Assert.Equal(second, queries.Find(courier.Id.Value));

        // та сама ревізія, а статус інший
        var error = Assert.Throws<InvalidDataException>(() => projector.Apply(second with { Status = "Active" }));
        Assert.Equal("revision_conflict", error.Message);
        Assert.Equal(second, queries.Find(courier.Id.Value));
    }

    [Fact]
    public void Rebuild_FromCurrentParticipants_ReplacesOnlyAfterSuccess()
    {
        var ivan = Courier("Петренко Іван");
        var olha = Courier("Коваль Ольга");
        var stale = ParticipantRow.From(ivan, 1);
        ivan.GrantRole(ParticipantRole.Recipient);
        projector.Apply(stale);

        // запис на час перебудови зупинено, беремо поточних учасників
        projector.Rebuild([ParticipantRow.From(ivan, 2), ParticipantRow.From(olha, 1)]);
        Assert.Equal(2, queries.WithRole("Courier").Count);
        Assert.Single(queries.WithRole("Recipient"));

        // перебудова з конфліктом падає, старе читання лишається
        var before = queries.WithRole("Courier");
        Assert.Throws<InvalidDataException>(() =>
            projector.Rebuild([ParticipantRow.From(olha, 1), ParticipantRow.From(olha, 1) with { Name = "Інша" }]));
        Assert.Equal(before, queries.WithRole("Courier"));
        Assert.Equal(ParticipantStatus.Active, ivan.Status);
    }
}
