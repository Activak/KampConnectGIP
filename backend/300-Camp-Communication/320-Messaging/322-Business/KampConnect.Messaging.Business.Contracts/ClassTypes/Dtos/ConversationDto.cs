namespace KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;

public enum ConversationKind
{
    Direct,

    Group,

    Announcement
}

public record ConversationDto(
    Guid ConversationId,
    ConversationKind ConversationType,
    Guid? CampId,
    Guid? GroupId,
    string? Title,
    List<ConversationParticipantDto> Participants,
    MessageDto? LastMessage,
    int UnreadCount,
    bool IsMuted);

/// <summary>Deelnemer aan een gesprek. Messaging kent enkel de id; de naam zit bij andere services.</summary>
public record ConversationParticipantDto(Guid UserId);

public record ConversationPageDto(
    List<ConversationDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
