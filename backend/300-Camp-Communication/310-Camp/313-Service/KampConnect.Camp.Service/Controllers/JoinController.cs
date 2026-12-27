using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KampConnect.Camp.Service.Controllers;

/// <summary>
/// Inschrijven via een kampcode (QR). Enige plek in Camp zonder tenant in het token:
/// de ouder is nog geen lid van de organisatie, de tenant volgt uit de code.
/// Rate limited tegen het raden van codes.
/// </summary>
[ApiController]
[Route("api/join/{code}")]
[Authorize(Policy = AuthorizationConstants.RequiresAuthenticationPolicy)]
[EnableRateLimiting(JoinRateLimitPolicy)]
public class JoinController(IJoinRequestService joinRequestService) : CampControllerBase
{
    public const string JoinRateLimitPolicy = "camp-join";

    #region Join
    [AllowAnonymous]
    [HttpGet]
    public Task<IActionResult> GetInvitePreview(string code, CancellationToken ct = default) =>
        ExecuteAnonymous(() => joinRequestService.GetInvitePreviewAsync(code, ct), r => Ok(r.Preview));

    [HttpPost]
    public Task<IActionResult> RequestJoin(string code, JoinRequestCreate request, CancellationToken ct = default) =>
        ExecuteWithoutTenant(userId => joinRequestService.RequestJoinAsync(userId, code, request, ct),
            r => Accepted(r.JoinRequest));
    #endregion
}
