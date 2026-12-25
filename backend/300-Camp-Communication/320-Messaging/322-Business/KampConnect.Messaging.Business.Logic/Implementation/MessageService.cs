using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Xml.Linq;
using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Business.Logic.Mapping;
using KampConnect.Messaging.Data.Entity.Messages;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.Extensions.Logging;

namespace KampConnect.Messaging.Business.Logic.Implementation;

public class MessageService(IConversationRepository conversationRepository,
                            IMessageRepository messageRepository,
                            TimeProvider timeProvider,
                            ILogger<MessageService> logger) : IMessageService
{
    // Zelfde maximum als de kolom body in de database
    private const int MaxBodyLength = 4000;

    public async Task<MessageResult> SendMessageAsync(MessagingUserContext user, Guid conversationId, MessageCreate request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Body))
        {
            return MessageResult.Invalid(new Dictionary<string, string[]> { ["Body"] = ["Required"] });
        }

        // Eerst trimmen, dan pas de lengte controleren
        var body = request.Body.Trim();

        if (body.Length > MaxBodyLength)
        {
            return MessageResult.Invalid(new Dictionary<string, string[]> { ["Body"] = ["TooLong"] });
        }

        // Enkel wie nu in het gesprek zit, mag iets sturen
        if (!await conversationRepository.IsActiveParticipantAsync(user.TenantId, conversationId, user.UserId, ct))
        {
            return MessageResult.Fail(MessagingError.ConversationNotFound);
        }

        var recipients = await conversationRepository.GetActiveParticipantIdsAsync(user.TenantId, conversationId, ct);

        if (!recipients.Any())
        {
            return MessageResult.Fail(MessagingError.ConversationNotFound);
        }

        var conversation = await conversationRepository.GetConversationByIdAsync(user.TenantId, conversationId, ct);

        if (conversation is null)
        {
            return MessageResult.Fail(MessagingError.ConversationNotFound);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var message = new Message
        {
            message_id = Guid.NewGuid(),
            conversation_id = conversationId,
            sender_user_id = user.UserId,
            body = body,
            sent_at = now
        };

        messageRepository.Add(message);
        conversation.last_message_at = now;

        // Eén keer opslaan: het bericht en last_message_at lukken of mislukken samen
        await messageRepository.SaveChangesAsync(ct);

        // Nooit de tekst van een bericht loggen
        logger.LogInformation("Message {MessageId} sent in conversation {ConversationId}", message.message_id, conversationId);

        return MessageResult.Ok(message: message.ToDto(), recipientUserIds: recipients);
    }

    public async Task<MessageResult> GetMessagesAsync(MessagingUserContext user, Guid conversationId, Guid? beforeMessageId, int limit, CancellationToken ct = default)
    {
        const int MaxLimit = 100;

        if (limit <= 0 || limit > MaxLimit)
        {
            return MessageResult.Invalid(new Dictionary<string, string[]> { ["Limit"] = ["Invalid"] });
        }

        // Enkel wie nu in het gesprek zit, mag iets lezen
        if (!await conversationRepository.IsActiveParticipantAsync(user.TenantId, conversationId, user.UserId, ct))
        {
            return MessageResult.Fail(MessagingError.ConversationNotFound);
        }

        var messages = await messageRepository.GetMessagesAsync(conversationId, beforeMessageId, limit, ct);

        var messageDtos = messages.Select(m => m.ToDto()).ToList();

        return MessageResult.Ok(messages: messageDtos);
    }
}
