using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

[ApiController]
[Route("api/camps/{campId:guid}/staff")]
[Authorize(Policy = CampPolicies.CampReader)]
public class StaffController(IStaffAssignmentService staffAssignmentService) : CampControllerBase
{
    #region Staff
    [HttpGet]
    public Task<IActionResult> GetStaff(Guid campId, CancellationToken ct = default) =>
        Execute(user => staffAssignmentService.GetStaffAsync(user, campId, ct), r => Ok(r.Assignments));

    [HttpPost]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> AssignStaff(Guid campId, StaffAssignmentCreate request, CancellationToken ct = default) =>
        Execute(user => staffAssignmentService.AssignStaffAsync(user, campId, request, ct),
            r => Created($"/api/camps/{campId}/staff/{r.Assignment!.StaffAssignmentId}", r.Assignment));

    [HttpDelete("{staffAssignmentId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> RevokeStaff(Guid campId, Guid staffAssignmentId, CancellationToken ct = default) =>
        Execute(user => staffAssignmentService.RevokeStaffAsync(user, campId, staffAssignmentId, ct), _ => NoContent());
    #endregion
}
