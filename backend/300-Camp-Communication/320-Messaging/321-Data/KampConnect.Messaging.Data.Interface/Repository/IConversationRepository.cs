using KampConnect.Messaging.Data.Entity.Conversations;

namespace KampConnect.Messaging.Data.Interface.Repository;

public interface IConversationRepository
{
    public Task<Conversation?> GetConversationByIdAsync(int tenantId, Guid conversationId, CancellationToken ct = default);

    public Task<bool> IsActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default);

    public Task<List<Guid>> GetActiveParticipantIdsAsync(int tenantId, Guid conversationId, CancellationToken ct = default);

    /// <summary>Gesprekken van een gebruiker, recentste eerst, met het totale aantal voor de paginering.</summary>
    public Task<(List<ConversationOverview> Items, int TotalCount)> GetOverviewsAsync(int tenantId, Guid userId, Guid? campId, int page, int pageSize, CancellationToken ct = default);

    public Task<ConversationOverview?> GetOverviewAsync(int tenantId, Guid userId, Guid conversationId, CancellationToken ct = default);

    /// <summary>Groepsgesprekken van een kamp, met alle deelnemers (ook wie vertrokken is).</summary>
    public Task<List<Conversation>> GetGroupConversationsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default);

    public Task<Guid?> GetDirectConversationIdAsync(int tenantId, Guid userId, Guid otherUserId, CancellationToken ct = default);

    public Task<ConversationParticipant?> GetActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default);

    public void AddParticipant(ConversationParticipant participant);

    public void AddConversation(Conversation conversation);

    public Task SaveChangesAsync(CancellationToken ct = default);
}

