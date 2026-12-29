using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Contracts.Constants;
using KampConnect.Identity.Business.Contracts.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using KampConnect.Shared.Contracts.Authorization;
using KampConnect.Identity.Service.Infrastructure;

namespace KampConnect.Identity.Service.Pages.OAuth2;

/// <summary>
/// De loginpagina (/oauth2/login).
/// <para>Zo past ze in de flow:</para>
/// <list type="number">
/// <item>De app opent /oauth2/authorize in een browser(venster).</item>
/// <item>Geen cookie → /oauth2/authorize stuurt door naar hier, met ?ReturnUrl=/oauth2/authorize?... </item>
/// <item>Gebruiker vult e-mail + wachtwoord in → <see cref="ILoginService"/> controleert.</item>
/// <item>Gelukt → cookie zetten (enkel "sub") en terug naar ReturnUrl → /oauth2/authorize gaat verder.</item>
/// <item>Nog geen passkey? Dan eerst langs /oauth2/passkey-setup (overslaan kan).</item>
/// </list>
/// Inloggen met een passkey kan ook: de knop op de pagina roept (via fetch) eerst
/// <see cref="OnPostPasskeyOptions"/> en daarna <see cref="OnPostPasskeyAsync"/> aan.
/// De cookie is dus enkel het bewijs "deze browser is ingelogd"; de app krijgt nooit deze cookie,
/// maar tokens via /oauth2/token.
/// </summary>
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class LoginModel(
    ILoginService loginService,
    IPasskeyService passkeyService,
    PasskeyCeremonyState ceremonyState) : PageModel
{
    /// <summary>Formuliervelden.</summary>
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>Waar naartoe na het inloggen (komt als query-parameter binnen, gaat mee als verborgen veld).</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Foutmelding boven het formulier.</summary>
    public string? ErrorMessage { get; private set; }

    public class LoginInput
    {
        [Required(ErrorMessage = "Vul je e-mailadres in.")]
        [EmailAddress(ErrorMessage = "Geef een geldig e-mailadres.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vul je wachtwoord in.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await loginService.ValidateCredentialsAsync(Input.Email, Input.Password, ip, ct);

        if (!result.Succeeded)
        {
            (Response.StatusCode, ErrorMessage) = ToError(result, "E-mailadres of wachtwoord is niet juist.");
            Input.Password = string.Empty; // wachtwoord nooit terug in de pagina zetten
            return Page();
        }

        await SignInAsync(result.UserId!.Value);

        // Nog geen passkey? Dan eerst voorstellen om er een toe te voegen (kan overgeslagen worden).
        var returnUrl = SafeReturnUrl(ReturnUrl);
        if (!await passkeyService.HasPasskeyAsync(result.UserId!.Value, ct))
        {
            return RedirectToPage("/OAuth2/PasskeySetup", new { ReturnUrl = returnUrl });
        }
        return LocalRedirect(returnUrl);
    }

    /// <summary>
    /// Passkey-login stap 1 (fetch vanuit de pagina): options voor navigator.credentials.get().
    /// POST + antiforgery-header, net als het formulier.
    /// </summary>
    public IActionResult OnPostPasskeyOptions()
    {
        var optionsJson = passkeyService.BeginLogin();
        ceremonyState.Save(HttpContext, PasskeyCeremony.Login, optionsJson);
        return Content(optionsJson, "application/json");
    }

    /// <summary>
    /// Passkey-login stap 2: het antwoord van het toestel controleren.
    /// Gelukt → zelfde cookie als bij een wachtwoord, en de URL om naartoe te gaan als JSON
    /// (het script navigeert zelf).
    /// <para>
    /// De return-URL komt binnen als <c>returnTo</c>, niet als <c>ReturnUrl</c>: staat er
    /// <c>?ReturnUrl=</c> op het LoginPath, dan maakt de cookie-handler bij SignInAsync zelf een
    /// 302-redirect. fetch() zou die volgen in plaats van onze JSON te krijgen.
    /// </para>
    /// </summary>
    public async Task<IActionResult> OnPostPasskeyAsync([FromQuery] string? returnTo, CancellationToken ct)
    {
        var optionsJson = ceremonyState.Take(HttpContext, PasskeyCeremony.Login);
        if (optionsJson is null)
        {
            return new JsonResult(new { error = "De passkey-aanvraag is verlopen. Probeer opnieuw." })
            { StatusCode = StatusCodes.Status400BadRequest };
        }

        using var reader = new StreamReader(Request.Body);
        var responseJson = await reader.ReadToEndAsync(ct);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await passkeyService.CompleteLoginAsync(optionsJson, responseJson, ip, ct);
        if (!result.Succeeded)
        {
            var (statusCode, message) = ToError(result, "Deze passkey werd niet herkend.");
            return new JsonResult(new { error = message }) { StatusCode = statusCode };
        }

        await SignInAsync(result.UserId!.Value);
        return new JsonResult(new { redirectUrl = SafeReturnUrl(returnTo) });
    }

    /// <summary>Cookie aanmaken met enkel de user_id. Rollen/tenant worden pas bij /authorize opgebouwd.</summary>
    private async Task SignInAsync(Guid userId)
    {
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(KampConnectClaimTypes.Subject, userId.ToString()));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    /// <summary>
    /// Enkel lokale URL's toelaten: anders kan iemand een link maken die na het inloggen
    /// naar een valse site stuurt ("open redirect").
    /// </summary>
    private string SafeReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/");

    /// <summary>Statuscodes volgens de spec: 401 foute gegevens, 423 vergrendeld.</summary>
    private static (int StatusCode, string Message) ToError(LoginResult result, string invalidMessage) => result.Failure switch
    {
        LoginFailure.LockedOut => (StatusCodes.Status423Locked,
            $"Te veel mislukte pogingen. Probeer opnieuw na {result.LockedUntilUtc?.ToLocalTime():HH:mm}."),
        LoginFailure.EmailNotVerified => (StatusCodes.Status401Unauthorized,
            "Bevestig eerst je e-mailadres via de link in je mailbox."),
        LoginFailure.Inactive => (StatusCodes.Status401Unauthorized,
            "Dit account is gedeactiveerd."),
        _ => (StatusCodes.Status401Unauthorized, invalidMessage)
    };
}
