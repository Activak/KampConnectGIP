using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

[ApiController]
[Route("api/camps/{campId:guid}/activities")]
[Authorize(Policy = CampPolicies.CampReader)]
public class ActivitiesController(IActivityService activityService) : CampControllerBase
{
    #region Activities
    [HttpGet]
    public Task<IActionResult> GetActivities(Guid campId, [FromQuery] Guid? groupId, CancellationToken ct = default) =>
        Execute(user => activityService.GetActivitiesAsync(user, campId, groupId, ct), r => Ok(r.Activities));

    [HttpPost]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> CreateActivity(Guid campId, ActivityCreate request, CancellationToken ct = default) =>
        Execute(user => activityService.CreateActivityAsync(user, campId, request, ct),
            r => Created($"/api/camps/{campId}/activities/{r.Activity!.ActivityId}", r.Activity));

    [HttpPut("{activityId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> UpdateActivity(Guid campId, Guid activityId, ActivityUpdate request, CancellationToken ct = default) =>
        Execute(user => activityService.UpdateActivityAsync(user, campId, activityId, request, ct), r => Ok(r.Activity));

    [HttpDelete("{activityId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> DeleteActivity(Guid campId, Guid activityId, CancellationToken ct = default) =>
        Execute(user => activityService.DeleteActivityAsync(user, campId, activityId, ct), _ => NoContent());
    #endregion
}
