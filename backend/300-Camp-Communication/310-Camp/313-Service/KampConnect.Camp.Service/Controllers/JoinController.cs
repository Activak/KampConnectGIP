using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KampConnect.Camp.Service.Controllers;

/// <summary>
/// Kampcode (QR): een kamp bekijken en inschrijven. De tenant volgt uit de code, niet uit het token:
/// de ouder is nog geen lid van de organisatie.
/// Bekijken (GET) kan zonder login; inschrijven (POST) vraagt een token, zonder <c>tenant_id</c>.
/// Rate limited tegen het raden van codes (per gebruiker, of per IP-adres zonder login).
/// </summary>
[ApiController]
[Route("api/join/{code}")]
[Authorize(Policy = AuthorizationConstants.RequiresAuthenticationPolicy)]
[EnableRateLimiting(JoinRateLimitPolicy)]
public class JoinController(IJoinRequestService joinRequestService) : CampControllerBase
{
    public const string JoinRateLimitPolicy = "camp-join";

    #region Join
    /// <summary>
    /// Toont het kamp bij een code, zonder login: de app laat eerst zien of het het juiste kamp is.
    /// Onbekende, vervallen of opgebruikte codes geven altijd 404.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public Task<IActionResult> GetInvitePreview(string code, CancellationToken ct = default) =>
        ExecuteAnonymous(() => joinRequestService.GetInvitePreviewAsync(code, ct), r => Ok(r.Preview));

    /// <summary>
    /// Vraagt inschrijving aan voor een kind uit het gezin van de ingelogde ouder.
    /// Token verplicht, zonder <c>tenant_id</c>.
    /// </summary>
    [HttpPost]
    public Task<IActionResult> RequestJoin(string code, JoinRequestCreate request, CancellationToken ct = default) =>
        ExecuteWithoutTenant(userId => joinRequestService.RequestJoinAsync(userId, code, request, ct),
            r => Accepted(r.JoinRequest));
    #endregion
}
