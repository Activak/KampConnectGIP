using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

[ApiController]
[Route("api/camps")]
[Authorize(Policy = CampPolicies.CampReader)]
public class CampsController(ICampService campService) : CampControllerBase
{
    #region Camps
    [HttpGet]
    public Task<IActionResult> GetCamps([FromQuery] CampStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default) =>
        Execute(user => campService.GetCampsAsync(user, status, page, pageSize, ct), r => Ok(r.Camps));

    [HttpGet("{campId:guid}")]
    public Task<IActionResult> GetCamp(Guid campId, CancellationToken ct = default) =>
        Execute(user => campService.GetCampByIdAsync(user, campId, ct), r => Ok(r.Camp));

    [HttpPost]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> CreateCamp(CampCreate request, CancellationToken ct = default) =>
        Execute(user => campService.CreateCampAsync(user, request, ct),
            r => CreatedAtAction(nameof(GetCamp), new { campId = r.Camp!.CampId }, r.Camp));

    [HttpPut("{campId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> UpdateCamp(Guid campId, CampUpdate request, CancellationToken ct = default) =>
        Execute(user => campService.UpdateCampAsync(user, campId, request, ct), r => Ok(r.Camp));

    [HttpDelete("{campId:guid}")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> DeleteCamp(Guid campId, CancellationToken ct = default) =>
        Execute(user => campService.DeleteCampAsync(user, campId, ct), _ => NoContent());
    #endregion

    #region Lifecycle
    [HttpPost("{campId:guid}/publish")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> PublishCamp(Guid campId, CancellationToken ct = default) =>
        Execute(user => campService.PublishCampAsync(user, campId, ct), r => Ok(r.Camp));

    [HttpPut("{campId:guid}/status")]
    [Authorize(Policy = CampPolicies.CampStaff)]
    public Task<IActionResult> UpdateStatus(Guid campId, CampStatusUpdate request, CancellationToken ct = default) =>
        Execute(user => campService.UpdateStatusAsync(user, campId, request, ct), r => Ok(r.Camp));
    #endregion
}
