using KampConnect.Messaging.Data.Entity.Conversations;

namespace KampConnect.Messaging.Data.Interface.Repository;

public interface IConversationRepository
{
    public Task<Conversation?> GetConversationByIdAsync(int tenantId, Guid conversationId, CancellationToken ct = default);

    public Task<bool> IsActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default);

    public Task<List<Guid>> GetActiveParticipantIdsAsync(int tenantId, Guid conversationId, CancellationToken ct = default);

    public Task<List<Conversation>>  GetConversationsByUserIdAsync(int tenantId, Guid userId, CancellationToken ct = default);

    public void AddConversation(Conversation conversation);

    public Task SaveChangesAsync(CancellationToken ct = default);
}

