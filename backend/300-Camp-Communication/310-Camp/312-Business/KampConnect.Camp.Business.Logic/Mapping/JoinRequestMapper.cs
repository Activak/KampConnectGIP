using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Business.Logic.Mapping;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;
using EntityStatus = KampConnect.Camp.Data.Entity.Invitations.JoinRequestStatus;
using Status = KampConnect.Camp.Business.Contracts.ClassTypes.JoinRequestStatus;

internal static class JoinRequestMapper
{
    public static JoinRequestDto ToDto(this CampJoinRequest request)
    {
        return new JoinRequestDto(JoinRequestId: request.join_request_id,
                                  CampId: request.camp_id,
                                  GuardianUserId: request.guardian_user_id,
                                  ChildUserId: request.child_user_id,
                                  ChildDisplayName: request.child_display_name,
                                  ChildBirthDate: request.child_birth_date,
                                  Status: request.status.ToContract(),
                                  RequestedAt: request.requested_at,
                                  DecidedAt: request.decided_at,
                                  ParticipantId: request.participant_id);
    }

    public static InvitePreviewDto ToPreviewDto(this Camp camp)
    {
        return new InvitePreviewDto(CampId: camp.camp_id,
                                    CampName: camp.name,
                                    Description: camp.description,
                                    Location: camp.location,
                                    StartDate: camp.start_date,
                                    EndDate: camp.end_date,
                                    AgeMin: camp.age_min,
                                    AgeMax: camp.age_max);
    }

    public static Status ToContract(this EntityStatus status)
    {
        return status switch
        {
            EntityStatus.pending => Status.Pending,
            EntityStatus.approved => Status.Approved,
            EntityStatus.rejected => Status.Rejected,
            _ => throw new InvalidOperationException($"Invalid join request status: {status}")
        };
    }
}
