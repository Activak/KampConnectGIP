using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Contracts.Interfaces;
using KampConnect.Identity.Service.Infrastructure;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace KampConnect.Identity.Service.Pages.OAuth2;

/// <summary>
/// "Passkey toevoegen?" (/oauth2/passkey-setup), getoond na inloggen met een wachtwoord
/// zolang de gebruiker nog geen passkey heeft.
/// <para>
/// Enkel voor een ingelogde browser (login-cookie). "Nu niet" of een browser zonder
/// passkey-ondersteuning gaat gewoon verder naar <see cref="ReturnUrl"/>
/// (meestal /oauth2/authorize, dat de login-flow afrondt).
/// </para>
/// </summary>
[Authorize]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class PasskeySetupModel(IPasskeyService passkeyService, PasskeyCeremonyState ceremonyState) : PageModel
{
    /// <summary>Waar naartoe na deze stap (komt mee van de loginpagina).</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Veilige versie van <see cref="ReturnUrl"/>: enkel lokale URL's (geen open redirect).</summary>
    public string ContinueUrl => Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        // Al een passkey (bv. pagina opnieuw geopend)? Dan niets meer vragen.
        if (CurrentUserId() is not { } userId || await passkeyService.HasPasskeyAsync(userId, ct))
        {
            return LocalRedirect(ContinueUrl);
        }
        return Page();
    }

    /// <summary>Stap 1 (fetch): options voor navigator.credentials.create().</summary>
    public async Task<IActionResult> OnPostOptionsAsync(CancellationToken ct)
    {
        var optionsJson = CurrentUserId() is { } userId
            ? await passkeyService.BeginRegistrationAsync(userId, ct)
            : null;
        if (optionsJson is null)
        {
            return Unauthorized();
        }

        ceremonyState.Save(HttpContext, PasskeyCeremony.Registration, optionsJson);
        return Content(optionsJson, "application/json");
    }

    /// <summary>Stap 2: het antwoord van het toestel controleren en de passkey bewaren.</summary>
    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken ct)
    {
        if (CurrentUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var optionsJson = ceremonyState.Take(HttpContext, PasskeyCeremony.Registration);
        if (optionsJson is null)
        {
            return new JsonResult(new { error = "De aanvraag is verlopen. Probeer opnieuw." })
            { StatusCode = StatusCodes.Status400BadRequest };
        }

        using var reader = new StreamReader(Request.Body);
        var responseJson = await reader.ReadToEndAsync(ct);

        var result = await passkeyService.CompleteRegistrationAsync(userId, optionsJson, responseJson, ct);
        return result.Error switch
        {
            PasskeyRegistrationError.None => new JsonResult(new { redirectUrl = ContinueUrl }),
            PasskeyRegistrationError.AlreadyRegistered => new JsonResult(new { error = "Deze passkey is al toegevoegd." })
            { StatusCode = StatusCodes.Status409Conflict },
            _ => new JsonResult(new { error = "De passkey kon niet toegevoegd worden. Probeer opnieuw." })
            { StatusCode = StatusCodes.Status400BadRequest }
        };
    }

    /// <summary>De user_id uit de login-cookie ("sub"), of null.</summary>
    private Guid? CurrentUserId() =>
        Guid.TryParse(User.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var id) ? id : null;
}
