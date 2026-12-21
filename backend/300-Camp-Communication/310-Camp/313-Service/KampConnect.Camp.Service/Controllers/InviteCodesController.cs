using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Service.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

// Kampcodes beheren: enkel leiding en organisatiebeheerders
[ApiController]
[Route("api/camps/{campId:guid}/invite-codes")]
[Authorize(Policy = CampPolicies.CampStaff)]
public class InviteCodesController(IInviteCodeService inviteCodeService) : CampControllerBase
{
    #region InviteCodes
    [HttpGet]
    public Task<IActionResult> GetInviteCodes(Guid campId, CancellationToken ct = default) =>
        Execute(user => inviteCodeService.GetInviteCodesAsync(user, campId, ct), r => Ok(r.InviteCodes));

    [HttpPost]
    public Task<IActionResult> CreateInviteCode(Guid campId, InviteCodeCreate request, CancellationToken ct = default) =>
        Execute(user => inviteCodeService.CreateInviteCodeAsync(user, campId, request, ct),
            r => Created($"/api/camps/{campId}/invite-codes/{r.InviteCode!.InviteCodeId}", r.InviteCode));

    [HttpPost("{inviteCodeId:guid}/revoke")]
    public Task<IActionResult> RevokeInviteCode(Guid campId, Guid inviteCodeId, CancellationToken ct = default) =>
        Execute(user => inviteCodeService.RevokeInviteCodeAsync(user, campId, inviteCodeId, ct), r => Ok(r.InviteCode));
    #endregion
}
