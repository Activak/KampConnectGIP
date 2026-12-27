using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Business.Logic.Implementation;
using KampConnect.Messaging.Data.Entity.Memberships;
using KampConnect.Messaging.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Messaging.Tests.Conversations;

public class ConversationServiceTests
{
    private readonly FakeStore _store = new();
    private readonly ConversationService _sut;
    private readonly MessagingUserContext _user = new(TenantId: 1, UserId: Guid.NewGuid());

    public ConversationServiceTests()
    {
        _sut = new ConversationService(
            new FakeConversationRepository(_store),
            new FakeMessageRepository(_store),
            new FakeCampMembershipRepository(_store),
            new FakeMessagingLock(),
            new FakeTimeProvider(DateTimeOffset.UtcNow),
            NullLogger<ConversationService>.Instance);
    }

    private void AddStaff(Guid userId, Guid campId, int tenantId = 1) =>
        _store.Staff.Add(new CampStaff { staff_assignment_id = Guid.NewGuid(), tenant_id = tenantId, camp_id = campId, staff_user_id = userId, is_active = true });

    [Fact]
    public async Task StartDirect_Twice_ReturnsSameConversation()
    {
        var other = Guid.NewGuid();
        var camp = Guid.NewGuid();
        AddStaff(_user.UserId, camp);
        AddStaff(other, camp);

        var first = await _sut.StartDirectConversationAsync(_user, new DirectConversationCreate(other));
        var second = await _sut.StartDirectConversationAsync(new MessagingUserContext(1, other), new DirectConversationCreate(_user.UserId));

        Assert.True(first.Created);
        Assert.False(second.Created);
        Assert.Equal(first.Conversation!.ConversationId, second.Conversation!.ConversationId);
        Assert.Equal(2, first.Conversation.Participants.Count);
    }

    [Fact]
    public async Task StartDirect_WithoutSharedCamp_ReturnsNotInSameCamp()
    {
        var other = Guid.NewGuid();
        var camp = Guid.NewGuid();
        AddStaff(_user.UserId, camp);
        AddStaff(other, Guid.NewGuid());
        AddStaff(other, camp, tenantId: 2); // zelfde kamp-id in een andere organisatie telt niet

        var result = await _sut.StartDirectConversationAsync(_user, new DirectConversationCreate(other));

        Assert.Equal(MessagingError.NotInSameCamp, result.Error);
    }

    [Fact]
    public async Task StartDirect_WithSelf_IsInvalid()
    {
        var result = await _sut.StartDirectConversationAsync(_user, new DirectConversationCreate(_user.UserId));

        Assert.Equal(MessagingError.ValidationFailed, result.Error);
    }

    [Fact]
    public async Task MarkRead_NeverGoesBack()
    {
        var conversation = _store.AddConversation(1, _user.UserId);
        var older = _store.AddMessage(conversation, DateTime.UtcNow.AddMinutes(-5));
        var newer = _store.AddMessage(conversation, DateTime.UtcNow);

        await _sut.MarkReadAsync(_user, conversation.conversation_id, new ConversationRead(newer.message_id));
        await _sut.MarkReadAsync(_user, conversation.conversation_id, new ConversationRead(older.message_id));

        Assert.Equal(newer.message_id, conversation.Participants.Single().last_read_message_id);
    }

    [Fact]
    public async Task MarkRead_MessageOfOtherConversation_ReturnsMessageNotFound()
    {
        var conversation = _store.AddConversation(1, _user.UserId);
        var foreign = _store.AddMessage(_store.AddConversation(1, Guid.NewGuid()), DateTime.UtcNow);

        var result = await _sut.MarkReadAsync(_user, conversation.conversation_id, new ConversationRead(foreign.message_id));

        Assert.Equal(MessagingError.MessageNotFound, result.Error);
    }

    [Fact]
    public async Task ConversationOfOtherTenant_IsNotFound()
    {
        var conversation = _store.AddConversation(tenantId: 2, _user.UserId);

        var get = await _sut.GetConversationAsync(_user, conversation.conversation_id);
        var mute = await _sut.MuteAsync(_user, conversation.conversation_id, new ConversationMute(true));

        Assert.Equal(MessagingError.ConversationNotFound, get.Error);
        Assert.Equal(MessagingError.ConversationNotFound, mute.Error);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 25)]
    public async Task GetConversations_InvalidPaging_IsInvalid(int page, int pageSize)
    {
        var result = await _sut.GetConversationsAsync(_user, null, page, pageSize);

        Assert.Equal(MessagingError.ValidationFailed, result.Error);
    }
}
