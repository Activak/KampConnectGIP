using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Groups;
using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

public class GroupService(
    ICampRepository campRepository,
    IGroupRepository groupRepository,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<GroupService> logger) : IGroupService
{
    #region GetGroupsAsync
    public async Task<GroupResult> GetGroupsAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: false, ct);
        if (camp is null)
        {
            return GroupResult.Fail(error);
        }

        var groups = await groupRepository.GetGroupsByCampIdAsync(campId, ct);

        return GroupResult.Ok(groups: groups.Select(g => g.ToDto()).ToList());
    }
    #endregion

    #region CreateGroupAsync
    public async Task<GroupResult> CreateGroupAsync(CampUserContext user, Guid campId, GroupCreate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredText("Name", request.Name, 100)
            .Ages(request.AgeMin, request.AgeMax);

        if (!validator.IsValid) return GroupResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return GroupResult.Fail(error);
        }

        var group = new Group
        {
            group_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            name = request.Name.Trim(),
            age_min = request.AgeMin,
            age_max = request.AgeMax,
            created_at = timeProvider.GetUtcNow().UtcDateTime
        };

        groupRepository.Add(group);
        await groupRepository.SaveChangesAsync(ct);

        // Messaging maakt hiervoor automatisch een groepschat aan
        await publishEndpoint.Publish(new GroupCreated
        {
            GroupId = group.group_id,
            CampId = camp.camp_id,
            TenantId = camp.tenant_id,
            Name = group.name
        }, ct);

        logger.LogInformation("Group {GroupId} created in camp {CampId}", group.group_id, camp.camp_id);

        return GroupResult.Ok(group: group.ToDto());
    }
    #endregion

    #region UpdateGroupAsync
    public async Task<GroupResult> UpdateGroupAsync(CampUserContext user, Guid campId, Guid groupId, GroupUpdate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredText("Name", request.Name, 100)
            .Ages(request.AgeMin, request.AgeMax);

        if (!validator.IsValid) return GroupResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return GroupResult.Fail(error);
        }

        var group = await groupRepository.GetGroupByIdAsync(campId, groupId, ct);
        if (group is null)
        {
            return GroupResult.Fail(CampError.GroupNotFound);
        }

        group.name = request.Name.Trim();
        group.age_min = request.AgeMin;
        group.age_max = request.AgeMax;
        group.updated_at = timeProvider.GetUtcNow().UtcDateTime;

        await groupRepository.SaveChangesAsync(ct);

        return GroupResult.Ok(group: group.ToDto());
    }
    #endregion

    #region DeleteGroupAsync
    public async Task<GroupResult> DeleteGroupAsync(CampUserContext user, Guid campId, Guid groupId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return GroupResult.Fail(error);
        }

        var group = await groupRepository.GetGroupByIdAsync(campId, groupId, ct);
        if (group is null)
        {
            return GroupResult.Fail(CampError.GroupNotFound);
        }

        // Eerst de kinderen verplaatsen of uit het kamp halen
        if (await groupRepository.HasActiveParticipantsAsync(groupId, ct))
        {
            return GroupResult.Fail(CampError.GroupHasActiveParticipants);
        }

        groupRepository.Remove(group);
        await groupRepository.SaveChangesAsync(ct);

        logger.LogInformation("Group {GroupId} deleted from camp {CampId}", groupId, campId);

        return GroupResult.Ok();
    }
    #endregion
}
