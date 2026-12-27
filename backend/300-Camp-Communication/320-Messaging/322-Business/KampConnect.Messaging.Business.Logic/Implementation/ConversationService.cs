using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Business.Logic.Mapping;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.Extensions.Logging;

namespace KampConnect.Messaging.Business.Logic.Implementation;

public class ConversationService(IConversationRepository conversationRepository,
                                 IMessageRepository messageRepository,
                                 ICampMembershipRepository membershipRepository,
                                 IMessagingLock messagingLock,
                                 TimeProvider timeProvider,
                                 ILogger<ConversationService> logger) : IConversationService
{
    private const int MaxPageSize = 100;

    #region Queries
    public async Task<ConversationResult> GetConversationsAsync(MessagingUserContext user, Guid? campId, int page, int pageSize, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();

        // Bovengrens op page: anders loopt (page - 1) * pageSize over
        if (page is < 1 or > 1_000_000) errors["Page"] = ["Invalid"];
        if (pageSize is < 1 or > MaxPageSize) errors["PageSize"] = ["Invalid"];
        if (errors.Count > 0) return ConversationResult.Invalid(errors);

        var (items, totalCount) = await conversationRepository.GetOverviewsAsync(user.TenantId, user.UserId, campId, page, pageSize, ct);

        return ConversationResult.Ok(page: new ConversationPageDto(items.Select(i => i.ToDto()).ToList(), page, pageSize, totalCount));
    }

    public async Task<ConversationResult> GetConversationAsync(MessagingUserContext user, Guid conversationId, CancellationToken ct = default)
    {
        var overview = await conversationRepository.GetOverviewAsync(user.TenantId, user.UserId, conversationId, ct);

        return overview is null
            ? ConversationResult.Fail(MessagingError.ConversationNotFound)
            : ConversationResult.Ok(conversation: overview.ToDto());
    }
    #endregion

    #region StartDirectConversationAsync
    public async Task<ConversationResult> StartDirectConversationAsync(MessagingUserContext user, DirectConversationCreate request, CancellationToken ct = default)
    {
        if (request.UserId == Guid.Empty || request.UserId == user.UserId)
        {
            return ConversationResult.Invalid(new Dictionary<string, string[]> { ["UserId"] = ["Invalid"] });
        }

        // Enkel met iemand binnen hetzelfde kamp
        var myCamps = await membershipRepository.GetCampIdsByUserIdAsync(user.TenantId, user.UserId, ct);
        var otherCamps = await membershipRepository.GetCampIdsByUserIdAsync(user.TenantId, request.UserId, ct);
        var sharedCamps = myCamps.Intersect(otherCamps).Order().ToList();

        if (sharedCamps.Count == 0)
        {
            return ConversationResult.Fail(MessagingError.NotInSameCamp);
        }

        // Zelfde sleutel voor beide personen: starten ze tegelijk, dan ontstaat er toch maar één gesprek
        Guid[] pair = [user.UserId, request.UserId];
        Array.Sort(pair);

        var conversationId = Guid.Empty;
        var created = false;

        await messagingLock.RunAsync($"direct:{user.TenantId}:{pair[0]}:{pair[1]}", async () =>
        {
            var existingId = await conversationRepository.GetDirectConversationIdAsync(user.TenantId, user.UserId, request.UserId, ct);
            if (existingId is not null)
            {
                conversationId = existingId.Value;
                return;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            conversationId = Guid.NewGuid();
            created = true;

            conversationRepository.AddConversation(new Conversation
            {
                conversation_id = conversationId,
                tenant_id = user.TenantId,
                conversation_type = ConversationType.direct,
                camp_id = sharedCamps[0],
                created_at = now
            });

            foreach (var userId in pair)
            {
                conversationRepository.AddParticipant(new ConversationParticipant
                {
                    conversation_participant_id = Guid.NewGuid(),
                    conversation_id = conversationId,
                    user_id = userId,
                    joined_at = now
                });
            }

            await conversationRepository.SaveChangesAsync(ct);
        }, ct);

        if (created)
        {
            logger.LogInformation("Direct conversation {ConversationId} created", conversationId);
        }

        var result = await GetConversationAsync(user, conversationId, ct);
        return result with { Created = created };
    }
    #endregion

    #region Mute and read
    public async Task<ConversationResult> MuteAsync(MessagingUserContext user, Guid conversationId, ConversationMute request, CancellationToken ct = default)
    {
        if (request.IsMuted is null)
        {
            return ConversationResult.Invalid(new Dictionary<string, string[]> { ["IsMuted"] = ["Required"] });
        }

        var participant = await conversationRepository.GetActiveParticipantAsync(user.TenantId, conversationId, user.UserId, ct);
        if (participant is null)
        {
            return ConversationResult.Fail(MessagingError.ConversationNotFound);
        }

        participant.is_muted = request.IsMuted.Value;
        await conversationRepository.SaveChangesAsync(ct);

        return ConversationResult.Ok();
    }

    public async Task<ConversationResult> MarkReadAsync(MessagingUserContext user, Guid conversationId, ConversationRead request, CancellationToken ct = default)
    {
        var participant = await conversationRepository.GetActiveParticipantAsync(user.TenantId, conversationId, user.UserId, ct);
        if (participant is null)
        {
            return ConversationResult.Fail(MessagingError.ConversationNotFound);
        }

        var message = await messageRepository.GetMessageByIdAsync(conversationId, request.MessageId, ct);
        if (message is null)
        {
            return ConversationResult.Fail(MessagingError.MessageNotFound);
        }

        // Nooit terug in de tijd: een trage tweede telefoon mag berichten niet opnieuw ongelezen maken
        if (participant.last_read_at is null || participant.last_read_at < message.sent_at)
        {
            participant.last_read_message_id = message.message_id;

            // Tijdstip van het bericht zelf (niet "nu"): wat intussen binnenkwam, blijft zo ongelezen
            participant.last_read_at = message.sent_at;
            await conversationRepository.SaveChangesAsync(ct);
        }

        return ConversationResult.Ok();
    }
    #endregion
}
