using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Data.Entity.Participants;

namespace KampConnect.Camp.Business.Logic.Mapping;

internal static class ParticipantMapper
{
    public static ParticipantDto ToDto(this Participant participant, string? displayName)
    {
        return new ParticipantDto(ParticipantId: participant.participant_id,
                                  ChildUserId: participant.child_user_id,
                                  DisplayName: displayName,
                                  GroupId: participant.group_id,
                                  JoinedAt: participant.joined_at,
                                  IsActive: participant.is_active);
    }
}
