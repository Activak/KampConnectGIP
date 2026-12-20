using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

public class ParticipantService(
    ICampRepository campRepository,
    IGroupRepository groupRepository,
    IParticipantRepository participantRepository,
    IUserSnapshotRepository userSnapshotRepository,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<ParticipantService> logger) : IParticipantService
{
    #region GetParticipantsAsync
    public async Task<ParticipantResult> GetParticipantsAsync(CampUserContext user, Guid campId, Guid? groupId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ParticipantResult.Fail(error);
        }

        var participants = await participantRepository.GetActiveParticipantsByCampIdAsync(campId, groupId, ct);

        // Namen in één keer uit het read model halen
        var names = await userSnapshotRepository.GetDisplayNamesAsync(participants.Select(p => p.child_user_id), ct);

        return ParticipantResult.Ok(participants: participants
            .Select(p => p.ToDto(names.GetValueOrDefault(p.child_user_id)))
            .ToList());
    }
    #endregion

    #region AddParticipantAsync
    public async Task<ParticipantResult> AddParticipantAsync(CampUserContext user, Guid campId, ParticipantCreate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredId("ChildUserId", request.ChildUserId)
            .RequiredId("GroupId", request.GroupId);

        if (!validator.IsValid) return ParticipantResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ParticipantResult.Fail(error);
        }

        // De groep moet bij dit kamp horen
        var group = await groupRepository.GetGroupByIdAsync(campId, request.GroupId, ct);
        if (group is null)
        {
            return ParticipantResult.Fail(CampError.GroupNotFound);
        }

        if (await participantRepository.IsActiveParticipantAsync(campId, request.ChildUserId, ct))
        {
            return ParticipantResult.Fail(CampError.AlreadyParticipant);
        }

        // TODO: synchroon bij de User-service nagaan of het kind bestaat en welke ouders gemachtigd zijn.
        // Die ouders komen in cmp_participant_guardian_scope; zonder scope ziet geen enkele ouder dit kamp.

        var participant = new Participant
        {
            participant_id = Guid.NewGuid(),
            camp_id = campId,
            group_id = group.group_id,
            child_user_id = request.ChildUserId,
            joined_at = timeProvider.GetUtcNow().UtcDateTime,
            is_active = true
        };

        participantRepository.Add(participant);
        await participantRepository.SaveChangesAsync(ct);

        await publishEndpoint.Publish(new ParticipantAdded
        {
            ParticipantId = participant.participant_id,
            CampId = campId,
            TenantId = camp.tenant_id,
            GroupId = participant.group_id,
            ChildUserId = participant.child_user_id
        }, ct);

        logger.LogInformation("Participant {ParticipantId} added to camp {CampId}", participant.participant_id, campId);

        var names = await userSnapshotRepository.GetDisplayNamesAsync([participant.child_user_id], ct);

        return ParticipantResult.Ok(participant: participant.ToDto(names.GetValueOrDefault(participant.child_user_id)));
    }
    #endregion

    #region MoveParticipantAsync
    public async Task<ParticipantResult> MoveParticipantAsync(CampUserContext user, Guid campId, Guid participantId, ParticipantMove request, CancellationToken ct = default)
    {
        var validator = new CampValidator().RequiredId("GroupId", request.GroupId);
        if (!validator.IsValid) return ParticipantResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ParticipantResult.Fail(error);
        }

        var participant = await participantRepository.GetParticipantByIdAsync(campId, participantId, ct);
        if (participant is null || !participant.is_active)
        {
            return ParticipantResult.Fail(CampError.ParticipantNotFound);
        }

        var group = await groupRepository.GetGroupByIdAsync(campId, request.GroupId, ct);
        if (group is null)
        {
            return ParticipantResult.Fail(CampError.GroupNotFound);
        }

        var fromGroupId = participant.group_id;

        // Al in die groep: niets te doen
        if (fromGroupId != group.group_id)
        {
            participant.group_id = group.group_id;
            await participantRepository.SaveChangesAsync(ct);

            // Chat- en belrechten schuiven mee via dit event
            await publishEndpoint.Publish(new ParticipantMoved
            {
                ParticipantId = participant.participant_id,
                CampId = campId,
                TenantId = camp.tenant_id,
                ChildUserId = participant.child_user_id,
                FromGroupId = fromGroupId,
                ToGroupId = group.group_id
            }, ct);

            logger.LogInformation("Participant {ParticipantId} moved to group {GroupId}", participant.participant_id, group.group_id);
        }

        var names = await userSnapshotRepository.GetDisplayNamesAsync([participant.child_user_id], ct);

        return ParticipantResult.Ok(participant: participant.ToDto(names.GetValueOrDefault(participant.child_user_id)));
    }
    #endregion

    #region RemoveParticipantAsync
    public async Task<ParticipantResult> RemoveParticipantAsync(CampUserContext user, Guid campId, Guid participantId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ParticipantResult.Fail(error);
        }

        var participant = await participantRepository.GetParticipantByIdAsync(campId, participantId, ct);
        if (participant is null || !participant.is_active)
        {
            return ParticipantResult.Fail(CampError.ParticipantNotFound);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Niet verwijderen maar afsluiten: de geschiedenis blijft bewaard
        participant.is_active = false;
        participant.left_at = now;

        // Ouders verliezen meteen hun zicht op dit kamp via dit kind
        foreach (var scope in participant.GuardianScopes.Where(s => s.is_active))
        {
            scope.is_active = false;
            scope.in_scope_until = now;
        }

        await participantRepository.SaveChangesAsync(ct);

        await publishEndpoint.Publish(new ParticipantRemoved
        {
            ParticipantId = participant.participant_id,
            CampId = campId,
            TenantId = camp.tenant_id,
            GroupId = participant.group_id,
            ChildUserId = participant.child_user_id
        }, ct);

        logger.LogInformation("Participant {ParticipantId} removed from camp {CampId}", participant.participant_id, campId);

        return ParticipantResult.Ok();
    }
    #endregion
}
