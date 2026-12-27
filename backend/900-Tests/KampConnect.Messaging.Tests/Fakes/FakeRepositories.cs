using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Memberships;
using KampConnect.Messaging.Data.Entity.Messages;
using KampConnect.Messaging.Data.Entity.Messaging;
using KampConnect.Messaging.Data.Interface;
using KampConnect.Messaging.Data.Interface.Repository;

namespace KampConnect.Messaging.Tests.Fakes;

// Eenvoudige in-memory opslag gedeeld door de fake repositories
public class FakeStore
{
    public List<Conversation> Conversations { get; } = [];
    public List<Message> Messages { get; } = [];
    public List<ProcessedEvent> ProcessedEvents { get; } = [];
    public List<CampStaff> Staff { get; } = [];
    public List<CampParticipant> Participants { get; } = [];
    public List<CampGuardian> Guardians { get; } = [];

    public Conversation AddConversation(int tenantId, params Guid[] userIds)
    {
        var conversation = new Conversation
        {
            conversation_id = Guid.NewGuid(),
            tenant_id = tenantId,
            conversation_type = ConversationType.group,
            created_at = DateTime.UtcNow
        };
        foreach (var userId in userIds)
        {
            conversation.Participants.Add(new ConversationParticipant { conversation_id = conversation.conversation_id, user_id = userId, Conversation = conversation });
        }
        Conversations.Add(conversation);
        return conversation;
    }

    public Message AddMessage(Conversation conversation, DateTime sentAt)
    {
        var message = new Message { message_id = Guid.NewGuid(), conversation_id = conversation.conversation_id, sender_user_id = Guid.NewGuid(), body = "Hallo", sent_at = sentAt };
        Messages.Add(message);
        return message;
    }
}

public class FakeConversationRepository(FakeStore store) : IConversationRepository
{
    private IEnumerable<ConversationParticipant> Active(int tenantId) =>
        store.Conversations.Where(c => c.tenant_id == tenantId).SelectMany(c => c.Participants).Where(p => p.left_at == null);

    private ConversationOverview ToOverview(Conversation c, Guid userId) => new(
        c, store.Messages.Where(m => m.conversation_id == c.conversation_id).MaxBy(m => m.sent_at), 0,
        c.Participants.Single(p => p.user_id == userId).is_muted,
        c.Participants.Where(p => p.left_at == null).Select(p => p.user_id).ToList());

    public Task<Conversation?> GetConversationByIdAsync(int tenantId, Guid conversationId, CancellationToken ct = default) =>
        Task.FromResult(store.Conversations.FirstOrDefault(c => c.conversation_id == conversationId && c.tenant_id == tenantId));

    public Task<bool> IsActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(Active(tenantId).Any(p => p.conversation_id == conversationId && p.user_id == userId));

    public Task<List<Guid>> GetActiveParticipantIdsAsync(int tenantId, Guid conversationId, CancellationToken ct = default) =>
        Task.FromResult(Active(tenantId).Where(p => p.conversation_id == conversationId).Select(p => p.user_id).ToList());

    public Task<(List<ConversationOverview> Items, int TotalCount)> GetOverviewsAsync(int tenantId, Guid userId, Guid? campId, int page, int pageSize, CancellationToken ct = default)
    {
        var all = store.Conversations.Where(c => c.tenant_id == tenantId && (campId is null || c.camp_id == campId) && c.Participants.Any(p => p.user_id == userId && p.left_at == null)).ToList();
        return Task.FromResult((all.Skip((page - 1) * pageSize).Take(pageSize).Select(c => ToOverview(c, userId)).ToList(), all.Count));
    }

    public Task<ConversationOverview?> GetOverviewAsync(int tenantId, Guid userId, Guid conversationId, CancellationToken ct = default) =>
        Task.FromResult(store.Conversations
            .Where(c => c.tenant_id == tenantId && c.conversation_id == conversationId && c.Participants.Any(p => p.user_id == userId && p.left_at == null))
            .Select(c => ToOverview(c, userId)).FirstOrDefault());

    public Task<List<Conversation>> GetGroupConversationsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Conversations.Where(c => c.tenant_id == tenantId && c.camp_id == campId && c.group_id != null && c.conversation_audience == ConversationAudience.group_guardians).ToList());

    public Task<Guid?> GetDirectConversationIdAsync(int tenantId, Guid userId, Guid otherUserId, CancellationToken ct = default) =>
        Task.FromResult(store.Conversations
            .Where(c => c.tenant_id == tenantId && c.conversation_type == ConversationType.direct && c.Participants.Any(p => p.user_id == userId) && c.Participants.Any(p => p.user_id == otherUserId))
            .Select(c => (Guid?)c.conversation_id).FirstOrDefault());

    public Task<ConversationParticipant?> GetActiveParticipantAsync(int tenantId, Guid conversationId, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(Active(tenantId).FirstOrDefault(p => p.conversation_id == conversationId && p.user_id == userId));

    public void AddConversation(Conversation conversation) => store.Conversations.Add(conversation);

    public void AddParticipant(ConversationParticipant participant) =>
        store.Conversations.Single(c => c.conversation_id == participant.conversation_id).Participants.Add(participant);

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}

public class FakeMessageRepository(FakeStore store) : IMessageRepository
{
    public Task<List<Message>> GetMessagesAsync(Guid conversationId, Guid? beforeMessageId, int limit, CancellationToken ct = default) =>
        Task.FromResult(store.Messages.Where(m => m.conversation_id == conversationId).OrderBy(m => m.sent_at).TakeLast(limit).ToList());

    public Task<Message?> GetMessageByIdAsync(Guid conversationId, Guid messageId, CancellationToken ct = default) =>
        Task.FromResult(store.Messages.FirstOrDefault(m => m.conversation_id == conversationId && m.message_id == messageId));

    public void Add(Message message) => store.Messages.Add(message);

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}

public class FakeProcessedEventRepository(FakeStore store) : IProcessedEventRepository
{
    public Task<bool> IsEventProcessedAsync(Guid eventId, CancellationToken ct = default) => Task.FromResult(store.ProcessedEvents.Any(e => e.event_id == eventId));

    public void AddProcessedEvent(ProcessedEvent processedEvent) => store.ProcessedEvents.Add(processedEvent);
}

public class FakeCampMembershipRepository(FakeStore store) : ICampMembershipRepository
{
    public Task<CampStaff?> GetStaffAsync(Guid staffAssignmentId, CancellationToken ct = default) =>
        Task.FromResult(store.Staff.FirstOrDefault(s => s.staff_assignment_id == staffAssignmentId));

    public Task<CampParticipant?> GetParticipantAsync(Guid participantId, CancellationToken ct = default) =>
        Task.FromResult(store.Participants.FirstOrDefault(p => p.participant_id == participantId));

    public Task<CampGuardian?> GetGuardianAsync(Guid participantId, Guid guardianUserId, CancellationToken ct = default) =>
        Task.FromResult(store.Guardians.FirstOrDefault(g => g.participant_id == participantId && g.guardian_user_id == guardianUserId));

    public Task<List<CampStaff>> GetActiveStaffByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Staff.Where(s => s.tenant_id == tenantId && s.camp_id == campId && s.is_active).ToList());

    public Task<List<CampParticipant>> GetActiveParticipantsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Participants.Where(p => p.tenant_id == tenantId && p.camp_id == campId && p.is_active).ToList());

    public Task<List<CampGuardian>> GetGuardiansByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Guardians.Where(g => g.tenant_id == tenantId && g.camp_id == campId).ToList());

    public Task<List<Guid>> GetCampIdsByUserIdAsync(int tenantId, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(store.Staff.Where(s => s.tenant_id == tenantId && s.staff_user_id == userId && s.is_active).Select(s => s.camp_id)
            .Union(store.Guardians.Where(g => g.tenant_id == tenantId && g.guardian_user_id == userId && store.Participants.Any(p => p.participant_id == g.participant_id && p.is_active)).Select(g => g.camp_id))
            .ToList());

    public void AddStaff(CampStaff staff) => store.Staff.Add(staff);

    public void AddParticipant(CampParticipant participant) => store.Participants.Add(participant);

    public void AddGuardian(CampGuardian guardian) => store.Guardians.Add(guardian);
}

public class FakeMessagingLock : IMessagingLock
{
    public Task RunAsync(string key, Func<Task> action, CancellationToken ct = default) => action();
}

public class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
