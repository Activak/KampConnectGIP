using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Data.Entity.Activities;

namespace KampConnect.Camp.Business.Logic.Mapping;

internal static class ActivityMapper
{
    public static ActivityDto ToDto(this Activity activity)
    {
        return new ActivityDto(ActivityId: activity.activity_id,
                               Title: activity.title,
                               Description: activity.description,
                               GroupId: activity.group_id,
                               StartsAt: activity.starts_at,
                               EndsAt: activity.ends_at);
    }
}
