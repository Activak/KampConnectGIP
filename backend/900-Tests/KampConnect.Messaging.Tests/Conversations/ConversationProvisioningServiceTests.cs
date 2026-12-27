using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Business.Logic.Implementation;
using KampConnect.Messaging.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Messaging.Tests.Conversations;

public class ConversationProvisioningServiceTests
{
    private const int Tenant = 1;
    private static readonly DateTime MovedAt = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeStore _store = new();
    private readonly ConversationProvisioningService _sut;
    private readonly Guid _camp = Guid.NewGuid();
    private readonly Guid _groupA = Guid.NewGuid();
    private readonly Guid _groupB = Guid.NewGuid();
    private readonly Guid _user = Guid.NewGuid();

    public ConversationProvisioningServiceTests()
    {
        _sut = new ConversationProvisioningService(
            new FakeProcessedEventRepository(_store),
            new FakeConversationRepository(_store),
            new FakeCampMembershipRepository(_store),
            new FakeMessagingLock(),
            new FakeTimeProvider(new DateTimeOffset(MovedAt)),
            NullLogger<ConversationProvisioningService>.Instance);
    }

    private Task CreateGroup(Guid groupId) => _sut.ProvisionGroupConversationAsync(Guid.NewGuid(), new GroupConversationCreate(Tenant, _camp, groupId, "Kabouters"));

    private Task AssignStaff(Guid? groupId, Guid? assignmentId = null) => _sut.AssignStaffAsync(Guid.NewGuid(), new StaffAssign(assignmentId ?? Guid.NewGuid(), Tenant, _camp, groupId, _user));

    private Task RevokeStaff(Guid? groupId, Guid assignmentId) => _sut.RevokeStaffAsync(Guid.NewGuid(), new StaffRevoke(assignmentId, Tenant, _camp, groupId, _user));

    private Task AddChild(Guid participantId, Guid groupId) => _sut.AddParticipantAsync(Guid.NewGuid(), new ParticipantAdd(participantId, Tenant, _camp, groupId, Guid.NewGuid()));

    private Task ApproveGuardian(Guid participantId) => _sut.ApproveGuardianAsync(Guid.NewGuid(), new GuardianApprove(participantId, Tenant, _camp, _user));

    private Task MoveChild(Guid participantId, Guid toGroupId, DateTime movedAt) => _sut.MoveParticipantAsync(Guid.NewGuid(), new ParticipantMove(participantId, Tenant, _camp, toGroupId, Guid.NewGuid(), movedAt));

    private Task RemoveChild(Guid participantId, Guid groupId) => _sut.RemoveParticipantAsync(Guid.NewGuid(), new ParticipantRemove(participantId, Tenant, _camp, groupId, Guid.NewGuid()));

    private bool IsIn(Guid groupId) => _store.Conversations.Single(c => c.group_id == groupId).Participants.Any(p => p.user_id == _user && p.left_at is null);

    [Fact]
    public async Task SameEventTwice_CreatesOneConversation()
    {
        var eventId = Guid.NewGuid();
        var request = new GroupConversationCreate(Tenant, _camp, _groupA, "Kabouters");

        await _sut.ProvisionGroupConversationAsync(eventId, request);
        await _sut.ProvisionGroupConversationAsync(eventId, request);

        Assert.Single(_store.Conversations);
        Assert.Single(_store.ProcessedEvents);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GroupStaff_JoinsOnlyOwnGroup_InAnyOrder(bool groupFirst)
    {
        if (groupFirst) await CreateGroup(_groupA);
        await AssignStaff(_groupA);
        if (!groupFirst) await CreateGroup(_groupA);
        await CreateGroup(_groupB);

        Assert.True(IsIn(_groupA));
        Assert.False(IsIn(_groupB));
    }

    [Fact]
    public async Task CampStaff_JoinsEveryGroup_AlsoLaterOnes()
    {
        await CreateGroup(_groupA);
        await AssignStaff(groupId: null);
        await CreateGroup(_groupB);

        Assert.True(IsIn(_groupA));
        Assert.True(IsIn(_groupB));
    }

    [Fact]
    public async Task RevokedStaff_Leaves_AndRejoinsWithSameRow()
    {
        var first = Guid.NewGuid();
        await CreateGroup(_groupA);
        await AssignStaff(_groupA, first);
        await RevokeStaff(_groupA, first);
        Assert.False(IsIn(_groupA));

        await AssignStaff(_groupA);

        Assert.True(IsIn(_groupA));
        Assert.Single(_store.Conversations.Single().Participants);
    }

    [Fact]
    public async Task RevokedBeforeAssigned_GivesNoAccess()
    {
        var assignmentId = Guid.NewGuid();
        await CreateGroup(_groupA);
        await RevokeStaff(_groupA, assignmentId);
        await AssignStaff(_groupA, assignmentId);

        Assert.False(IsIn(_groupA));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Guardian_JoinsGroupOfChild_InAnyOrder(bool childFirst)
    {
        var child = Guid.NewGuid();
        await CreateGroup(_groupA);
        if (childFirst) await AddChild(child, _groupA);
        await ApproveGuardian(child);
        if (!childFirst) await AddChild(child, _groupA);

        Assert.True(IsIn(_groupA));
    }

    [Fact]
    public async Task GuardianWithTwoChildren_StaysUntilLastChildLeaves()
    {
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();
        await CreateGroup(_groupA);
        foreach (var child in new[] { first, second })
        {
            await AddChild(child, _groupA);
            await ApproveGuardian(child);
        }

        await RemoveChild(first, _groupA);
        Assert.True(IsIn(_groupA));

        await RemoveChild(second, _groupA);
        Assert.False(IsIn(_groupA));
    }

    [Fact]
    public async Task MovedChild_MovesGuardian_AndIgnoresOlderMove()
    {
        var child = Guid.NewGuid();
        await CreateGroup(_groupA);
        await CreateGroup(_groupB);
        await AddChild(child, _groupA);
        await ApproveGuardian(child);

        await MoveChild(child, _groupB, MovedAt);
        await MoveChild(child, _groupA, MovedAt.AddMinutes(-5));

        Assert.False(IsIn(_groupA));
        Assert.True(IsIn(_groupB));
    }
}
