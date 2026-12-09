using Participants.Domain.Model.Entities;
using Participants.Domain.Model.Events;
using Participants.Domain.Model.ValueObjects;
using Xunit;

namespace CourierLab.Tests.Participants.Domain;

public sealed class ParticipantTests
{
    private static readonly FullName CourierName = new("Петренко Іван");

    [Fact]
    public void Register_WithNameAndRole_IsActiveAndRaisesEvent()
    {
        var participant = Participant.Register(ParticipantId.New(), CourierName, ParticipantRole.Courier);

        Assert.Equal(ParticipantStatus.Active, participant.Status);
        Assert.True(participant.CanActAs(ParticipantRole.Courier));
        Assert.False(participant.CanActAs(ParticipantRole.Recipient));
        Assert.IsType<ParticipantRegistered>(Assert.Single(participant.Events));
    }

    [Fact]
    public void Register_WithoutRoles_Rejects()
    {
        Assert.Throws<System.ArgumentException>(
            () => Participant.Register(ParticipantId.New(), CourierName));
    }

    [Fact]
    public void GrantRole_ToActiveParticipant_AddsRoleAndRaisesEvent()
    {
        var participant = Participant.Register(ParticipantId.New(), CourierName, ParticipantRole.Courier);

        participant.GrantRole(ParticipantRole.Recipient);

        Assert.True(participant.CanActAs(ParticipantRole.Recipient));
        var granted = Assert.IsType<RoleGranted>(participant.Events[^1]);
        Assert.Equal(ParticipantRole.Recipient, granted.Role);
    }

    [Fact]
    public void GrantRole_AlreadyHeld_RejectsWithoutChanges()
    {
        var participant = Participant.Register(ParticipantId.New(), CourierName, ParticipantRole.Courier);
        var eventsBefore = participant.Events.ToArray();
        var rolesBefore = participant.Roles.ToArray();

        Assert.Throws<System.InvalidOperationException>(() => participant.GrantRole(ParticipantRole.Courier));

        Assert.Equal(eventsBefore, participant.Events.ToArray());
        Assert.Equal(rolesBefore, participant.Roles.ToArray());
    }

    [Fact]
    public void Deactivate_ThenCannotActInAnyRole()
    {
        var participant = Participant.Register(
            ParticipantId.New(), CourierName, ParticipantRole.Courier, ParticipantRole.Recipient);

        participant.Deactivate();

        Assert.Equal(ParticipantStatus.Deactivated, participant.Status);
        Assert.False(participant.CanActAs(ParticipantRole.Courier));
        Assert.False(participant.CanActAs(ParticipantRole.Recipient));
        Assert.IsType<ParticipantDeactivated>(participant.Events[^1]);
    }

    [Fact]
    public void Deactivated_GrantRole_RejectsWithoutChanges()
    {
        var participant = Participant.Register(ParticipantId.New(), CourierName, ParticipantRole.Courier);
        participant.Deactivate();
        var eventsBefore = participant.Events.ToArray();
        var rolesBefore = participant.Roles.ToArray();

        Assert.Throws<System.InvalidOperationException>(() => participant.GrantRole(ParticipantRole.Dispatcher));

        Assert.Equal(ParticipantStatus.Deactivated, participant.Status);
        Assert.Equal(eventsBefore, participant.Events.ToArray());
        Assert.Equal(rolesBefore, participant.Roles.ToArray());
    }
}
