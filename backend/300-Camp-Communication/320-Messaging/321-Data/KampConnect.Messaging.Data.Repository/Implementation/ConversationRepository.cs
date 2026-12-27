using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Messaging.Data.Repository.Implementation;

public class ConversationRepository(KampConnectMessagingDbContext context) : IConversationRepository
{
    public void AddConversation(Conversation conversation) =>
        context.Conversations.Add(conversation);

    public Task<List<Guid>> GetActiveParticipantIdsAsync(int tenantId, Guid conversationId, CancellationToken ct = default) =>
        context.ConversationParticipants
            .AsNoTracking()
            .Where(p => p.conversation_id == conversationId && p.left_at == null && p.Conversation!.tenant_id == tenantId)
            .Select(p => p.user_id)
            .ToListAsync(ct);

    public Task<Conversation?> GetConversationByIdAsync(int tenantId, Guid conversationId, CancellationToken ct = default) =>
        context.Conversations.FirstOrDefaultAsync(c => c.conversation_id == conversationId && c.tenant_id == tenantId, ct);

    public Task<List<Conversation>> GetConversationsByUserIdAsync(int tenantId, Guid userId, CancellationToken ct = default) =>
        context.Conversations
            .AsNoTracking()
            .Where(c => c.tenant_id == tenantId && c.Participants.Any(p => p.user_id == userId && p.left_at == null))
            .OrderByDescending(c => c.last_message_at ?? c.created_at)
            .ToListAsync(ct);

    public Task<bool> IsActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default) =>
        context.ConversationParticipants.AnyAsync(p => p.conversation_id == conversationId && p.user_id == userId && p.left_at == null && p.Conversation!.tenant_id == tenantId, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);
}

