using System;
using System.Collections.Generic;
using System.Text;

namespace KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;

public record MessageDto(
    Guid MessageId,
    Guid ConversationId,
    Guid SenderUserId,
    string Body,
    DateTime SentAt,
    DateTime? EditedAt,
    bool IsDeleted);
