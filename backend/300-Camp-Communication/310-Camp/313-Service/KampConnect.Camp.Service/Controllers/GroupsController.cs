using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

[ApiController]
[Route("api/camps/{campId:guid}/groups")]
[Authorize(Policy = CampPolicies.CampReader)]
public class GroupsController(IGroupService groupService) : CampControllerBase
{
    #region Groups
    [HttpGet]
    public Task<IActionResult> GetGroups(Guid campId, CancellationToken ct = default) =>
        Execute(user => groupService.GetGroupsAsync(user, campId, ct), r => Ok(r.Groups));

    [HttpPost]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> CreateGroup(Guid campId, GroupCreate request, CancellationToken ct = default) =>
        Execute(user => groupService.CreateGroupAsync(user, campId, request, ct),
            r => Created($"/api/camps/{campId}/groups/{r.Group!.GroupId}", r.Group));

    [HttpPut("{groupId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> UpdateGroup(Guid campId, Guid groupId, GroupUpdate request, CancellationToken ct = default) =>
        Execute(user => groupService.UpdateGroupAsync(user, campId, groupId, request, ct), r => Ok(r.Group));

    [HttpDelete("{groupId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> DeleteGroup(Guid campId, Guid groupId, CancellationToken ct = default) =>
        Execute(user => groupService.DeleteGroupAsync(user, campId, groupId, ct), _ => NoContent());
    #endregion
}
