using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Requests;

namespace KampConnect.Messaging.Business.Contracts.Interfaces;

public interface IConversationService
{
    public Task<ConversationResult> GetConversationsAsync(MessagingUserContext user, Guid? campId, int page, int pageSize, CancellationToken ct = default);

    public Task<ConversationResult> GetConversationAsync(MessagingUserContext user, Guid conversationId, CancellationToken ct = default);

    /// <summary>Start een 1-op-1-gesprek, of geeft het bestaande terug.</summary>
    public Task<ConversationResult> StartDirectConversationAsync(MessagingUserContext user, DirectConversationCreate request, CancellationToken ct = default);

    public Task<ConversationResult> MuteAsync(MessagingUserContext user, Guid conversationId, ConversationMute request, CancellationToken ct = default);

    /// <summary>Markeert alles tot en met dit bericht als gelezen.</summary>
    public Task<ConversationResult> MarkReadAsync(MessagingUserContext user, Guid conversationId, ConversationRead request, CancellationToken ct = default);
}
