using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Data.Entity.Messages;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Messaging.Data.Repository.Implementation;

public class MessageRepository(KampConnectMessagingDbContext context) : IMessageRepository
{
    public void Add(Message message) => context.Messages.Add(message);

    public Task<Message?> GetMessageByIdAsync(Guid conversationId, Guid messageId, CancellationToken ct = default) =>
        context.Messages
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.message_id == messageId && m.conversation_id == conversationId, ct);

    public async Task<List<Message>> GetMessagesAsync(Guid conversationId, Guid? beforeMessageId, int limit, CancellationToken ct = default)
    {
        // Basis: alle berichten van dit gesprek (er gaat nog niets naar de database)
        IQueryable<Message> query = context.Messages
            .AsNoTracking()
            .Where(m => m.conversation_id == conversationId);

        // Enkel als de app oudere berichten wil laden
        if (beforeMessageId.HasValue)
        {
            // Wanneer is dat bericht verstuurd? DateTime? zodat "niet gevonden" null geeft
            DateTime? beforeSentAt = await query
                .Where(m => m.message_id == beforeMessageId.Value)
                .Select(m => (DateTime?)m.sent_at)
                .FirstOrDefaultAsync(ct);

            // Bericht bestaat niet in dit gesprek: niets om terug te geven
            if (beforeSentAt is null)
            {
                return [];
            }

            // Hou alleen de berichten over die ouder zijn
            query = query.Where(m => m.sent_at < beforeSentAt.Value);
        }

        // Nieuwste eerst, zodat Take de laatste berichten neemt en niet de oudste
        List<Message> messages = await query
            .OrderByDescending(m => m.sent_at)
            .ThenByDescending(m => m.message_id) // vaste volgorde bij hetzelfde tijdstip
            .Take(limit)
            .ToListAsync(ct);

        // Omdraaien: het oudste bericht staat bovenaan in de chat
        messages.Reverse();

        return messages;
    }

    public async Task SaveChangesAsync(CancellationToken ct = default) => await context.SaveChangesAsync(ct);
}
