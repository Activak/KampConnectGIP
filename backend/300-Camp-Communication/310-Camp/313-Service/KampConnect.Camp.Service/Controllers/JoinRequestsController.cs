using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

// Aanvragen via een kampcode beoordelen: enkel leiding en organisatiebeheerders
[ApiController]
[Route("api/camps/{campId:guid}/join-requests")]
[Authorize(Policy = CampPolicies.CampStaff)]
public class JoinRequestsController(IJoinRequestService joinRequestService) : CampControllerBase
{
    #region JoinRequests
    [HttpGet]
    public Task<IActionResult> GetPendingJoinRequests(Guid campId, CancellationToken ct = default) =>
        Execute(user => joinRequestService.GetPendingJoinRequestsAsync(user, campId, ct), r => Ok(r.JoinRequests));

    [HttpPost("{joinRequestId:guid}/approve")]
    public Task<IActionResult> ApproveJoinRequest(Guid campId, Guid joinRequestId, JoinRequestApprove request, CancellationToken ct = default) =>
        Execute(user => joinRequestService.ApproveJoinRequestAsync(user, campId, joinRequestId, request, ct), r => Ok(r.JoinRequest));

    [HttpPost("{joinRequestId:guid}/reject")]
    public Task<IActionResult> RejectJoinRequest(Guid campId, Guid joinRequestId, CancellationToken ct = default) =>
        Execute(user => joinRequestService.RejectJoinRequestAsync(user, campId, joinRequestId, ct), r => Ok(r.JoinRequest));
    #endregion
}
