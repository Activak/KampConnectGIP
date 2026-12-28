using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Service.Authorization;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Camp.Service.Controllers;

// Gedeeld door alle Camp-controllers: gebruiker uit het token halen en fouten naar HTTP vertalen
public abstract class CampControllerBase : ControllerBase
{
    #region Helpers
    // Haalt tenant en gebruiker op, roept de business aan en vertaalt fouten naar HTTP
    protected async Task<IActionResult> Execute<TResult>(Func<CampUserContext, Task<TResult>> action, Func<TResult, IActionResult> onSuccess)
        where TResult : ICampResult
    {
        if (!Guid.TryParse(User.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var userId))
        {
            return Unauthorized();
        }

        // Token zonder (geldige) tenant krijgt geen toegang tot organisatiegegevens
        if (!int.TryParse(User.FindFirst(KampConnectClaimTypes.TenantId)?.Value, out var tenantId))
        {
            return Forbid();
        }

        var isStaff = CampPolicies.StaffRoles.Any(role => User.HasClaim(KampConnectClaimTypes.Roles, role));

        var result = await action(new CampUserContext(tenantId, userId, isStaff));
        return result.Succeeded ? onSuccess(result) : ToError(result);
    }

    // Zonder tenant: enkel voor inschrijven via een kampcode (de tenant volgt dan uit de code)
    protected async Task<IActionResult> ExecuteWithoutTenant<TResult>(Func<Guid, Task<TResult>> action, Func<TResult, IActionResult> onSuccess)
        where TResult : ICampResult
    {
        if (!Guid.TryParse(User.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var userId))
        {
            return Unauthorized();
        }

        var result = await action(userId);
        return result.Succeeded ? onSuccess(result) : ToError(result);
    }

    /// <summary>
    /// Voert een actie uit zonder ingelogde gebruiker of tenant, bv. het kamp bij een kampcode tonen.
    /// Controleert zelf niets: de actie moet <c>[AllowAnonymous]</c> hebben, en mag enkel gegevens
    /// teruggeven die iedereen met de code mag zien.
    /// </summary>
    protected async Task<IActionResult> ExecuteAnonymous<TResult>(
        Func<Task<TResult>> action, Func<TResult, IActionResult> onSuccess)
        where TResult : ICampResult
    {
        var result = await action();
        return result.Succeeded ? onSuccess(result) : ToError(result);
    }

    // Fouten volgens RFC 7807 (Problem Details), zoals in de OpenAPI
    private IActionResult ToError(ICampResult result) => result.Error switch
    {
        CampError.ValidationFailed => ValidationProblem(new ValidationProblemDetails(result.ValidationErrors ?? new Dictionary<string, string[]>())),
        CampError.CampNotFound or CampError.GroupNotFound or CampError.ParticipantNotFound
            or CampError.StaffAssignmentNotFound or CampError.ActivityNotFound or CampError.InviteCodeNotFound
            or CampError.InvalidInviteCode or CampError.JoinRequestNotFound => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status404NotFound),
        CampError.NotAuthorized => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status403Forbidden),
        _ => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status409Conflict)
    };
    #endregion
}
