using Handover.Domain.Model.Entities;
using Handover.Domain.Model.ValueObjects;
using Xunit;

namespace CourierLab.Tests.Handover.Domain;

public sealed class ValueObjectTests
{
    [Fact]
    public void Authorization_ToSelf_Rejects()
    {
        Assert.Throws<System.ArgumentException>(() => new Authorization(Fixture.Addressee, Fixture.Addressee));
    }

    [Fact]
    public void Authorization_WithSameParties_AreEqual()
    {
        Assert.Equal(
            new Authorization(Fixture.Addressee, Fixture.DutyOfficer),
            new Authorization(Fixture.Addressee, Fixture.DutyOfficer));
    }

    [Fact]
    public void Handover_WithSameDataButDifferentIds_AreDifferentEntities()
    {
        var shipment = ShipmentId.New();
        var first = ShipmentHandover.Open(HandoverId.New(), shipment, Fixture.Addressee);
        var second = ShipmentHandover.Open(HandoverId.New(), shipment, Fixture.Addressee);

        Assert.NotEqual(first, second);
    }
}
