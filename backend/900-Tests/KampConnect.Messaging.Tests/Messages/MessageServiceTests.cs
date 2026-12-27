using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Business.Logic.Implementation;
using KampConnect.Messaging.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace KampConnect.Messaging.Tests.Messages;

public class MessageServiceTests
{
    private readonly FakeStore _store = new();
    private readonly MessageService _sut;
    private readonly MessagingUserContext _user = new(TenantId: 1, UserId: Guid.NewGuid());

    public MessageServiceTests()
    {
        _sut = new MessageService(new FakeConversationRepository(_store), new FakeMessageRepository(_store),
            new FakeTimeProvider(DateTimeOffset.UtcNow), NullLogger<MessageService>.Instance);
    }

    [Fact]
    public async Task Send_TrimsBody_AndReturnsRecipients()
    {
        var other = Guid.NewGuid();
        var conversation = _store.AddConversation(1, _user.UserId, other);

        var result = await _sut.SendMessageAsync(_user, conversation.conversation_id, new MessageCreate("  Hallo  "));

        Assert.Equal("Hallo", result.Message!.Body);
        Assert.Contains(other, result.RecipientUserIds!);
        Assert.Equal(result.Message.SentAt, conversation.last_message_at);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Send_EmptyBody_IsInvalid(string? body)
    {
        var conversation = _store.AddConversation(1, _user.UserId);

        var result = await _sut.SendMessageAsync(_user, conversation.conversation_id, new MessageCreate(body!));

        Assert.Equal(MessagingError.ValidationFailed, result.Error);
    }

    [Fact]
    public async Task FormerParticipant_CannotSendOrRead()
    {
        var conversation = _store.AddConversation(1, _user.UserId);
        conversation.Participants.Single().left_at = DateTime.UtcNow;

        var send = await _sut.SendMessageAsync(_user, conversation.conversation_id, new MessageCreate("Hallo"));
        var read = await _sut.GetMessagesAsync(_user, conversation.conversation_id, null, 50);

        Assert.Equal(MessagingError.ConversationNotFound, send.Error);
        Assert.Equal(MessagingError.ConversationNotFound, read.Error);
        Assert.Empty(_store.Messages);
    }

    [Fact]
    public async Task DeletedMessage_HasNoBody()
    {
        var conversation = _store.AddConversation(1, _user.UserId);
        _store.AddMessage(conversation, DateTime.UtcNow).deleted_at = DateTime.UtcNow;

        var result = await _sut.GetMessagesAsync(_user, conversation.conversation_id, null, 50);

        var message = Assert.Single(result.Messages!);
        Assert.True(message.IsDeleted);
        Assert.Empty(message.Body);
    }
}
