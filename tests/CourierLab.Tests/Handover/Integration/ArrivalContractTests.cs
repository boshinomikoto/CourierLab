using System.Text.Json;
using System.Text.Json.Nodes;
using Handover.Integration.Validation;
using Xunit;

namespace CourierLab.Tests.Handover.Integration;

public sealed class ArrivalContractTests
{
    [Fact]
    public void MissingAnyRequiredField_IsRejectedWithoutRecording()
    {
        var json = ArrivalMessages.Json(ArrivalMessages.Valid());
        var received = new ReceivedArrivals();

        // прибираємо по одному полю і щоразу чекаємо відмову
        foreach (var name in JsonNode.Parse(json)!.AsObject().Select(p => p.Key).ToArray())
        {
            var copy = JsonNode.Parse(json)!.AsObject();
            copy.Remove(name);

            Assert.Throws<JsonException>(() => received.Register(copy.ToJsonString(), ArrivalMessages.Now));
            Assert.Equal(0, received.Count);
        }
    }

    [Theory]
    [InlineData("version")]
    [InlineData("state")]
    [InlineData("null")]
    public void InvalidValue_IsRejectedWithoutRecording(string kind)
    {
        var data = JsonNode.Parse(ArrivalMessages.Json(ArrivalMessages.Valid()))!.AsObject();
        if (kind == "version") data["Version"] = 2;
        if (kind == "state") data["StateCode"] = "DELIVERED";
        if (kind == "null") data["TripId"] = null;
        var received = new ReceivedArrivals();

        Assert.Throws<JsonException>(() => received.Register(data.ToJsonString(), ArrivalMessages.Now));
        Assert.Equal(0, received.Count);
    }

    [Fact]
    public void ExactRepeat_IsDuplicateWithoutNewRecord()
    {
        var json = ArrivalMessages.Json(ArrivalMessages.Valid());
        var received = new ReceivedArrivals();

        Assert.Equal(ReceiveResult.Accepted, received.Register(json, ArrivalMessages.Now));
        Assert.Equal(ReceiveResult.Duplicate, received.Register(json, ArrivalMessages.Now));
        Assert.Equal(1, received.Count);
    }

    [Fact]
    public void SameMessageId_WithOtherContent_IsConflict()
    {
        var m = ArrivalMessages.Valid();
        var received = new ReceivedArrivals();
        received.Register(ArrivalMessages.Json(m), ArrivalMessages.Now);

        // той самий MessageId, але інший рейс
        var changed = m with { TripId = Guid.NewGuid() };

        Assert.Throws<InvalidDataException>(() => received.Register(ArrivalMessages.Json(changed), ArrivalMessages.Now));
        Assert.Equal(1, received.Count);
    }
}
