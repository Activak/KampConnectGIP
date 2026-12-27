using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Interface;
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

    public async Task<(List<ConversationOverview> Items, int TotalCount)> GetOverviewsAsync(int tenantId, Guid userId, Guid? campId, int page, int pageSize, CancellationToken ct = default)
    {
        var memberships = ActiveMemberships(tenantId, userId);

        if (campId.HasValue)
        {
            memberships = memberships.Where(p => p.Conversation!.camp_id == campId.Value);
        }

        var totalCount = await memberships.CountAsync(ct);

        var pageQuery = memberships
            .OrderByDescending(p => p.Conversation!.last_message_at ?? p.Conversation!.created_at)
            .ThenBy(p => p.conversation_id) // vaste volgorde, anders kan een gesprek op twee pagina's staan
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        return (await ToOverview(pageQuery).ToListAsync(ct), totalCount);
    }

    public Task<ConversationOverview?> GetOverviewAsync(int tenantId, Guid userId, Guid conversationId, CancellationToken ct = default) =>
        ToOverview(ActiveMemberships(tenantId, userId).Where(p => p.conversation_id == conversationId))
            .FirstOrDefaultAsync(ct);

    public Task<List<Conversation>> GetGroupConversationsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        context.Conversations
            .Include(c => c.Participants)
            .Where(c => c.tenant_id == tenantId && c.camp_id == campId && c.group_id != null
                        && c.conversation_audience == ConversationAudience.group_guardians)
            .ToListAsync(ct);

    public Task<Guid?> GetDirectConversationIdAsync(int tenantId, Guid userId, Guid otherUserId, CancellationToken ct = default) =>
        context.Conversations
            .Where(c => c.tenant_id == tenantId && c.conversation_type == ConversationType.direct
                        && c.Participants.Any(p => p.user_id == userId && p.left_at == null)
                        && c.Participants.Any(p => p.user_id == otherUserId && p.left_at == null))
            .Select(c => (Guid?)c.conversation_id)
            .FirstOrDefaultAsync(ct);

    public Task<ConversationParticipant?> GetActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default) =>
        context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.conversation_id == conversationId && p.user_id == userId && p.left_at == null && p.Conversation!.tenant_id == tenantId, ct);

    // Rechtstreeks via de DbSet: zo is de rij zeker "nieuw" voor EF, ook met een zelf gekozen id
    public void AddParticipant(ConversationParticipant participant) =>
        context.ConversationParticipants.Add(participant);

    public Task<bool> IsActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default) =>
        context.ConversationParticipants.AnyAsync(p => p.conversation_id == conversationId && p.user_id == userId && p.left_at == null && p.Conversation!.tenant_id == tenantId, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);

    // Basis voor "mijn gesprekken": enkel waar de gebruiker nu in zit, binnen de eigen organisatie
    private IQueryable<ConversationParticipant> ActiveMemberships(int tenantId, Guid userId) =>
        context.ConversationParticipants
            .AsNoTracking()
            .Where(p => p.user_id == userId && p.left_at == null && p.Conversation!.tenant_id == tenantId);

    // Ongelezen = berichten van anderen na het laatst gelezen bericht (of na het toetreden)
    private static IQueryable<ConversationOverview> ToOverview(IQueryable<ConversationParticipant> memberships) =>
        memberships.Select(p => new ConversationOverview(
            p.Conversation!,
            p.Conversation!.Messages.OrderByDescending(m => m.sent_at).ThenByDescending(m => m.message_id).FirstOrDefault(),
            p.Conversation!.Messages.Count(m => m.sender_user_id != p.user_id && m.deleted_at == null && m.sent_at > (p.last_read_at ?? p.joined_at)),
            p.is_muted,
            p.Conversation!.Participants.Where(o => o.left_at == null).Select(o => o.user_id).ToList()));
}

