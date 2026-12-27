using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Messages;

namespace KampConnect.Messaging.Data.Interface;

/// <summary>Een gesprek zoals één gebruiker het in zijn lijst ziet.</summary>
public record ConversationOverview(
    Conversation Conversation,
    Message? LastMessage,
    int UnreadCount,
    bool IsMuted,
    List<Guid> ParticipantUserIds);
