using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Invitations;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;
using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;
using EntityPurpose = KampConnect.Camp.Data.Entity.Invitations.InviteCodePurpose;
using EntityStatus = KampConnect.Camp.Data.Entity.Invitations.JoinRequestStatus;

public class JoinRequestService(
    ICampRepository campRepository,
    ICampInviteCodeRepository inviteCodeRepository,
    ICampJoinRequestRepository joinRequestRepository,
    IGroupRepository groupRepository,
    IParticipantRepository participantRepository,
    IUserSnapshotRepository userSnapshotRepository,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<JoinRequestService> logger) : IJoinRequestService
{
    #region GetInvitePreviewAsync
    public async Task<JoinRequestResult> GetInvitePreviewAsync(string code, CancellationToken ct = default)
    {
        var inviteCode = await FindUsableCodeAsync(code, ct);
        if (inviteCode is null)
        {
            return JoinRequestResult.Fail(CampError.InvalidInviteCode);
        }

        return JoinRequestResult.Ok(preview: inviteCode.Camp!.ToPreviewDto());
    }
    #endregion

    #region RequestJoinAsync
    public async Task<JoinRequestResult> RequestJoinAsync(Guid guardianUserId, string code, JoinRequestCreate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredId("ChildUserId", request.ChildUserId)
            .RequiredText("ChildFirstName", request.ChildFirstName, 100)
            .RequiredText("ChildLastName", request.ChildLastName, 100);

        if (!validator.IsValid) return JoinRequestResult.Invalid(validator.Errors);

        var inviteCode = await FindUsableCodeAsync(code, ct);
        if (inviteCode is null)
        {
            return JoinRequestResult.Fail(CampError.InvalidInviteCode);
        }

        var camp = inviteCode.Camp!;

        // Al ingeschreven én deze ouder heeft al toegang: niets meer te vragen.
        // (Is het kind ingeschreven via de andere ouder, dan mag deze ouder wel nog toegang vragen.)
        var participant = await participantRepository.GetActiveParticipantByChildAsync(camp.camp_id, request.ChildUserId, ct);
        if (participant is not null && participant.GuardianScopes.Any(s => s.guardian_user_id == guardianUserId && s.is_active))
        {
            return JoinRequestResult.Fail(CampError.AlreadyParticipant);
        }

        if (await joinRequestRepository.HasPendingRequestAsync(camp.camp_id, request.ChildUserId, ct))
        {
            return JoinRequestResult.Fail(CampError.AlreadyRequested);
        }

        // Als laatste: een plek innemen. Atomair in de database, zodat max_uses nooit overschreden wordt.
        if (!await inviteCodeRepository.TryUseAsync(inviteCode.invite_code_id, ct))
        {
            return JoinRequestResult.Fail(CampError.InviteCodeUsedUp);
        }

        var joinRequest = new CampJoinRequest
        {
            join_request_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            invite_code_id = inviteCode.invite_code_id,
            guardian_user_id = guardianUserId,
            child_user_id = request.ChildUserId,
            child_display_name = $"{request.ChildFirstName.Trim()} {request.ChildLastName.Trim()}",
            child_birth_date = request.ChildBirthDate,
            status = EntityStatus.pending,
            requested_at = timeProvider.GetUtcNow().UtcDateTime
        };

        joinRequestRepository.Add(joinRequest);
        await joinRequestRepository.SaveChangesAsync(ct);

        logger.LogInformation("Join request {JoinRequestId} for camp {CampId} by guardian {GuardianUserId}",
            joinRequest.join_request_id, camp.camp_id, guardianUserId);

        return JoinRequestResult.Ok(joinRequest: joinRequest.ToDto());
    }
    #endregion

    #region GetPendingJoinRequestsAsync
    public async Task<JoinRequestResult> GetPendingJoinRequestsAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return JoinRequestResult.Fail(error);
        }

        var requests = await joinRequestRepository.GetJoinRequestsByCampIdAsync(campId, EntityStatus.pending, ct);

        return JoinRequestResult.Ok(joinRequests: requests.Select(r => r.ToDto()).ToList());
    }
    #endregion

    #region ApproveJoinRequestAsync
    public async Task<JoinRequestResult> ApproveJoinRequestAsync(CampUserContext user, Guid campId, Guid joinRequestId, JoinRequestApprove request, CancellationToken ct = default)
    {
        var validator = new CampValidator().RequiredId("GroupId", request.GroupId);
        if (!validator.IsValid) return JoinRequestResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return JoinRequestResult.Fail(error);
        }

        var joinRequest = await joinRequestRepository.GetJoinRequestByIdAsync(campId, joinRequestId, ct);
        if (joinRequest is null)
        {
            return JoinRequestResult.Fail(CampError.JoinRequestNotFound);
        }

        if (joinRequest.status != EntityStatus.pending)
        {
            return JoinRequestResult.Fail(CampError.JoinRequestAlreadyDecided);
        }

        if (IsClosed(camp))
        {
            return JoinRequestResult.Fail(CampError.CampClosed);
        }

        var group = await groupRepository.GetGroupByIdAsync(campId, request.GroupId, ct);
        if (group is null)
        {
            return JoinRequestResult.Fail(CampError.GroupNotFound);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Al ingeschreven (bv. via de andere ouder)? Dan enkel toegang voor deze ouder; de groep blijft.
        var participant = await participantRepository.GetActiveParticipantByChildAsync(campId, joinRequest.child_user_id, ct);
        var isNewParticipant = participant is null;
        if (participant is null)
        {
            participant = new Participant
            {
                participant_id = Guid.NewGuid(),
                camp_id = campId,
                group_id = group.group_id,
                child_user_id = joinRequest.child_user_id,
                joined_at = now,
                is_active = true
            };
            participantRepository.Add(participant);
        }

        if (!participant.GuardianScopes.Any(s => s.guardian_user_id == joinRequest.guardian_user_id && s.is_active))
        {
            participantRepository.AddGuardianScope(new ParticipantGuardianScope
            {
                participant_guardian_scope_id = Guid.NewGuid(),
                participant_id = participant.participant_id,
                guardian_user_id = joinRequest.guardian_user_id,
                in_scope_since = now,
                is_active = true
            });
        }

        // Naam van het kind in het read model, zodat de leiding ze in de lijsten ziet
        await userSnapshotRepository.UpsertAsync(joinRequest.child_user_id, joinRequest.child_display_name, joinRequest.child_birth_date, now, ct);

        joinRequest.status = EntityStatus.approved;
        joinRequest.decided_at = now;
        joinRequest.decided_by_user_id = user.UserId;
        joinRequest.participant_id = participant.participant_id;

        // Eén SaveChanges: deelnemer, scope, naam en aanvraag samen (zelfde DbContext)
        await joinRequestRepository.SaveChangesAsync(ct);

        if (isNewParticipant)
        {
            await publishEndpoint.Publish(new ParticipantAdded
            {
                ParticipantId = participant.participant_id,
                CampId = campId,
                TenantId = camp.tenant_id,
                GroupId = participant.group_id,
                ChildUserId = participant.child_user_id
            }, ct);
        }

        // Identity geeft de ouder hierop de rol guardian binnen de organisatie
        await publishEndpoint.Publish(new GuardianApproved
        {
            JoinRequestId = joinRequest.join_request_id,
            CampId = campId,
            TenantId = camp.tenant_id,
            GuardianUserId = joinRequest.guardian_user_id,
            ParticipantId = participant.participant_id,
            ChildUserId = participant.child_user_id
        }, ct);

        logger.LogInformation("Join request {JoinRequestId} approved by user {UserId}", joinRequestId, user.UserId);

        return JoinRequestResult.Ok(joinRequest: joinRequest.ToDto());
    }
    #endregion

    #region RejectJoinRequestAsync
    public async Task<JoinRequestResult> RejectJoinRequestAsync(CampUserContext user, Guid campId, Guid joinRequestId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return JoinRequestResult.Fail(error);
        }

        var joinRequest = await joinRequestRepository.GetJoinRequestByIdAsync(campId, joinRequestId, ct);
        if (joinRequest is null)
        {
            return JoinRequestResult.Fail(CampError.JoinRequestNotFound);
        }

        if (joinRequest.status != EntityStatus.pending)
        {
            return JoinRequestResult.Fail(CampError.JoinRequestAlreadyDecided);
        }

        // Geen rol, geen deelnemer: er is nog niets toegekend, dus er valt ook niets in te trekken
        joinRequest.status = EntityStatus.rejected;
        joinRequest.decided_at = timeProvider.GetUtcNow().UtcDateTime;
        joinRequest.decided_by_user_id = user.UserId;
        await joinRequestRepository.SaveChangesAsync(ct);

        logger.LogInformation("Join request {JoinRequestId} rejected by user {UserId}", joinRequestId, user.UserId);

        return JoinRequestResult.Ok(joinRequest: joinRequest.ToDto());
    }
    #endregion

    #region Helpers
    // Bruikbaar = bestaat, voor ouders, actief, en het kamp is gepubliceerd en niet afgelopen.
    // Altijd dezelfde fout naar buiten: we verraden niet waarom een code niet werkt.
    private async Task<CampInviteCode?> FindUsableCodeAsync(string code, CancellationToken ct)
    {
        var normalized = InviteCodeRules.Normalize(code ?? string.Empty);
        if (normalized.Length != InviteCodeRules.CodeLength)
        {
            return null;
        }

        var inviteCode = await inviteCodeRepository.GetInviteCodeByCodeAsync(normalized, ct);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (inviteCode?.Camp is null
            || inviteCode.purpose != EntityPurpose.guardian
            || !InviteCodeRules.IsActive(inviteCode, now)
            || !inviteCode.Camp.is_published
            || IsClosed(inviteCode.Camp))
        {
            return null;
        }

        return inviteCode;
    }

    private static bool IsClosed(Camp camp) => camp.status is EntityCampStatus.passed or EntityCampStatus.archived;
    #endregion
}
