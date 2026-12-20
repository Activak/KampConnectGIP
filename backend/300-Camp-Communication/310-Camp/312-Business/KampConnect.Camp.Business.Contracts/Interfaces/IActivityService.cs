using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

public interface IActivityService
{
    public Task<ActivityResult> GetActivitiesAsync(CampUserContext user, Guid campId, Guid? groupId, CancellationToken ct = default);

    public Task<ActivityResult> CreateActivityAsync(CampUserContext user, Guid campId, ActivityCreate request, CancellationToken ct = default);

    public Task<ActivityResult> UpdateActivityAsync(CampUserContext user, Guid campId, Guid activityId, ActivityUpdate request, CancellationToken ct = default);

    public Task<ActivityResult> DeleteActivityAsync(CampUserContext user, Guid campId, Guid activityId, CancellationToken ct = default);
}
