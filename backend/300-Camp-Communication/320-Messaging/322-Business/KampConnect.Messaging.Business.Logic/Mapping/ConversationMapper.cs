using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Interface;

namespace KampConnect.Messaging.Business.Logic.Mapping;

internal static class ConversationMapper
{
    public static ConversationDto ToDto(this ConversationOverview overview)
    {
        var conversation = overview.Conversation;

        return new ConversationDto(
                ConversationId: conversation.conversation_id,
                ConversationType: conversation.conversation_type switch
                {
                    ConversationType.direct => ConversationKind.Direct,
                    ConversationType.group => ConversationKind.Group,
                    ConversationType.announcement => ConversationKind.Announcement,
                    _ => throw new InvalidOperationException($"Unknown conversation type {conversation.conversation_type}.")
                },
                CampId: conversation.camp_id,
                GroupId: conversation.group_id,
                Title: conversation.title,
                Participants: overview.ParticipantUserIds.Select(id => new ConversationParticipantDto(id)).ToList(),
                LastMessage: overview.LastMessage?.ToDto(),
                UnreadCount: overview.UnreadCount,
                IsMuted: overview.IsMuted);
    }
}
