using System;
using System.Collections.Generic;
using System.Text;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Messaging.Business.Contracts.ClassTypes.Results;

public enum MessagingError
{
    None,

    ValidationFailed,

    ConversationNotFound,

    MessageNotFound,

    NotInSameCamp
}


public record MessageResult(
    bool Succeeded,
    MessagingError Error = MessagingError.None,
    MessageDto? Message = null,
    List<MessageDto>? Messages = null,
    List<Guid>? RecipientUserIds = null,
    IDictionary<string, string[]>? ValidationErrors = null) : IMessagingResult
{
    public static MessageResult Ok(MessageDto? message = null, List<MessageDto>? messages = null, List<Guid>? recipientUserIds = null) => new(true, Message: message, Messages: messages, RecipientUserIds: recipientUserIds);

    public static MessageResult Fail(MessagingError error) => new(false, error);

    public static MessageResult Invalid(IDictionary<string, string[]> errors) => new(false, MessagingError.ValidationFailed, ValidationErrors: errors);
}
