using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Activities;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

public class ActivityService(
    ICampRepository campRepository,
    IGroupRepository groupRepository,
    IActivityRepository activityRepository,
    TimeProvider timeProvider,
    ILogger<ActivityService> logger) : IActivityService
{
    #region GetActivitiesAsync
    public async Task<ActivityResult> GetActivitiesAsync(CampUserContext user, Guid campId, Guid? groupId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: false, ct);
        if (camp is null)
        {
            return ActivityResult.Fail(error);
        }

        var activities = await activityRepository.GetActivitiesByCampIdAsync(campId, groupId, ct);

        return ActivityResult.Ok(activities: activities.Select(a => a.ToDto()).ToList());
    }
    #endregion

    #region CreateActivityAsync
    public async Task<ActivityResult> CreateActivityAsync(CampUserContext user, Guid campId, ActivityCreate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredText("Title", request.Title, 150)
            .Period(request.StartsAt, request.EndsAt);

        if (!validator.IsValid) return ActivityResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ActivityResult.Fail(error);
        }

        // Zonder groep geldt de activiteit voor het hele kamp
        if (request.GroupId is not null && await groupRepository.GetGroupByIdAsync(campId, request.GroupId.Value, ct) is null)
        {
            return ActivityResult.Fail(CampError.GroupNotFound);
        }

        var activity = new Activity
        {
            activity_id = Guid.NewGuid(),
            camp_id = campId,
            group_id = request.GroupId,
            title = request.Title.Trim(),
            description = request.Description?.Trim(),
            starts_at = request.StartsAt.ToUniversalTime(),
            ends_at = request.EndsAt.ToUniversalTime(),
            created_at = timeProvider.GetUtcNow().UtcDateTime
        };

        activityRepository.Add(activity);
        await activityRepository.SaveChangesAsync(ct);

        logger.LogInformation("Activity {ActivityId} created in camp {CampId}", activity.activity_id, campId);

        return ActivityResult.Ok(activity: activity.ToDto());
    }
    #endregion

    #region UpdateActivityAsync
    public async Task<ActivityResult> UpdateActivityAsync(CampUserContext user, Guid campId, Guid activityId, ActivityUpdate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredText("Title", request.Title, 150)
            .Period(request.StartsAt, request.EndsAt);

        if (!validator.IsValid) return ActivityResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ActivityResult.Fail(error);
        }

        var activity = await activityRepository.GetActivityByIdAsync(campId, activityId, ct);
        if (activity is null)
        {
            return ActivityResult.Fail(CampError.ActivityNotFound);
        }

        if (request.GroupId is not null && await groupRepository.GetGroupByIdAsync(campId, request.GroupId.Value, ct) is null)
        {
            return ActivityResult.Fail(CampError.GroupNotFound);
        }

        activity.title = request.Title.Trim();
        activity.description = request.Description?.Trim();
        activity.group_id = request.GroupId;
        activity.starts_at = request.StartsAt.ToUniversalTime();
        activity.ends_at = request.EndsAt.ToUniversalTime();
        activity.updated_at = timeProvider.GetUtcNow().UtcDateTime;

        await activityRepository.SaveChangesAsync(ct);

        return ActivityResult.Ok(activity: activity.ToDto());
    }
    #endregion

    #region DeleteActivityAsync
    public async Task<ActivityResult> DeleteActivityAsync(CampUserContext user, Guid campId, Guid activityId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return ActivityResult.Fail(error);
        }

        var activity = await activityRepository.GetActivityByIdAsync(campId, activityId, ct);
        if (activity is null)
        {
            return ActivityResult.Fail(CampError.ActivityNotFound);
        }

        activityRepository.Remove(activity);
        await activityRepository.SaveChangesAsync(ct);

        logger.LogInformation("Activity {ActivityId} deleted from camp {CampId}", activityId, campId);

        return ActivityResult.Ok();
    }
    #endregion
}
