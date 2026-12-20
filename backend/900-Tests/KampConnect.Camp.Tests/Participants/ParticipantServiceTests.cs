using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Implementation;
using KampConnect.Camp.Tests.Fakes;
using KampConnect.Shared.Messaging.Contracts.Camp;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Camp.Tests.Participants;

public class ParticipantServiceTests
{
    private readonly FakeStore _store = new();
    private readonly FakePublishEndpoint _publisher = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly ParticipantService _sut;

    private static readonly CampUserContext Staff = new(TenantId: 1, UserId: Guid.NewGuid(), IsStaff: true);

    public ParticipantServiceTests()
    {
        _sut = new ParticipantService(
            new FakeCampRepository(_store),
            new FakeGroupRepository(_store),
            new FakeParticipantRepository(_store),
            new FakeUserSnapshotRepository(_store),
            _publisher,
            _time,
            NullLogger<ParticipantService>.Instance);
    }

    [Fact]
    public async Task AddParticipant_AddsActiveParticipantWithDisplayName()
    {
        var camp = _store.AddCamp();
        var group = _store.AddGroup(camp);
        var childId = Guid.NewGuid();
        _store.DisplayNames[childId] = "Lotte Peeters";

        var result = await _sut.AddParticipantAsync(Staff, camp.camp_id, new ParticipantCreate(childId, group.group_id));

        Assert.True(result.Succeeded);
        Assert.Equal("Lotte Peeters", result.Participant!.DisplayName);
        Assert.True(result.Participant.IsActive);
        Assert.IsType<ParticipantAdded>(Assert.Single(_publisher.Published));
    }

    [Fact]
    public async Task AddParticipant_Twice_ReturnsAlreadyParticipant()
    {
        var camp = _store.AddCamp();
        var group = _store.AddGroup(camp);
        var childId = Guid.NewGuid();

        await _sut.AddParticipantAsync(Staff, camp.camp_id, new ParticipantCreate(childId, group.group_id));
        var second = await _sut.AddParticipantAsync(Staff, camp.camp_id, new ParticipantCreate(childId, group.group_id));

        Assert.Equal(CampError.AlreadyParticipant, second.Error);
        Assert.Single(_store.Participants);
    }

    [Fact]
    public async Task AddParticipant_GroupOfOtherCamp_ReturnsGroupNotFound()
    {
        var camp = _store.AddCamp();
        var otherGroup = _store.AddGroup(_store.AddCamp());

        var result = await _sut.AddParticipantAsync(Staff, camp.camp_id, new ParticipantCreate(Guid.NewGuid(), otherGroup.group_id));

        Assert.Equal(CampError.GroupNotFound, result.Error);
    }

    [Fact]
    public async Task MoveParticipant_PublishesMovedWithBothGroups()
    {
        var camp = _store.AddCamp();
        var from = _store.AddGroup(camp, "Kabouters");
        var to = _store.AddGroup(camp, "Jonggivers");
        var participant = _store.AddParticipant(camp, from);

        var result = await _sut.MoveParticipantAsync(Staff, camp.camp_id, participant.participant_id, new ParticipantMove(to.group_id));

        Assert.True(result.Succeeded);
        Assert.Equal(to.group_id, participant.group_id);
        var moved = Assert.IsType<ParticipantMoved>(Assert.Single(_publisher.Published));
        Assert.Equal(from.group_id, moved.FromGroupId);
        Assert.Equal(to.group_id, moved.ToGroupId);
    }

    [Fact]
    public async Task RemoveParticipant_DeactivatesParticipantAndGuardianScopes()
    {
        var camp = _store.AddCamp();
        var group = _store.AddGroup(camp);
        var participant = _store.AddParticipant(camp, group, guardianUserId: Guid.NewGuid());

        var result = await _sut.RemoveParticipantAsync(Staff, camp.camp_id, participant.participant_id);

        Assert.True(result.Succeeded);
        Assert.False(participant.is_active);
        Assert.Equal(_time.Now.UtcDateTime, participant.left_at);
        var scope = Assert.Single(participant.GuardianScopes);
        Assert.False(scope.is_active);
        Assert.IsType<ParticipantRemoved>(Assert.Single(_publisher.Published));
    }

    [Fact]
    public async Task GetParticipants_Guardian_ReturnsNotAuthorized()
    {
        var camp = _store.AddCamp();
        var guardian = new CampUserContext(1, Guid.NewGuid(), IsStaff: false);

        var result = await _sut.GetParticipantsAsync(guardian, camp.camp_id, groupId: null);

        Assert.Equal(CampError.NotAuthorized, result.Error);
    }
}
