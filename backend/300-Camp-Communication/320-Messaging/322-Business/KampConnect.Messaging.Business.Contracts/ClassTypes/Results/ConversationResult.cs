using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Messaging.Business.Contracts.ClassTypes.Results;

public record ConversationResult(
    bool Succeeded,
    MessagingError Error = MessagingError.None,
    ConversationDto? Conversation = null,
    ConversationPageDto? Page = null,
    bool Created = false,
    IDictionary<string, string[]>? ValidationErrors = null) : IMessagingResult
{
    public static ConversationResult Ok(ConversationDto? conversation = null, ConversationPageDto? page = null, bool created = false) => new(true, Conversation: conversation, Page: page, Created: created);

    public static ConversationResult Fail(MessagingError error) => new(false, error);

    public static ConversationResult Invalid(IDictionary<string, string[]> errors) => new(false, MessagingError.ValidationFailed, ValidationErrors: errors);
}
