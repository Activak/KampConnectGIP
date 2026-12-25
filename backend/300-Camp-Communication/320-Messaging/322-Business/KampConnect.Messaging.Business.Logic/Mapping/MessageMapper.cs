using System;
using System.Collections.Generic;
using System.Text;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Messaging.Data.Entity.Messages;

namespace KampConnect.Messaging.Business.Logic.Mapping;

internal static class MessageMapper
{
    public static MessageDto ToDto(this Message message)
    {
        return new MessageDto(
                MessageId: message.message_id,
                ConversationId: message.conversation_id,
                SenderUserId: message.sender_user_id,
                // Tekst van een verwijderd bericht nooit meesturen
                Body: message.deleted_at is null ? message.body : string.Empty,
                SentAt: message.sent_at,
                EditedAt: message.edited_at,
                IsDeleted: message.deleted_at != null);
    }
}

