using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace KampConnect.Identity.Service.Infrastructure;

/// <summary>Welke passkey-stap: inloggen of een passkey toevoegen.</summary>
public enum PasskeyCeremony
{
    Login,
    Registration
}

/// <summary>
/// Bewaart de passkey-options (met de challenge) tussen "begin" en "complete".
/// <para>
/// We bewaren ze in een cookie, <b>versleuteld en ondertekend</b> met Data Protection
/// (de sleutels staan in de database, dus dit werkt ook met meerdere pods).
/// De browser kan de inhoud dus niet lezen of aanpassen. De cookie is 5 minuten geldig
/// en wordt na één poging verwijderd.
/// </para>
/// <para>
/// Elke stap heeft een eigen "purpose": options van het inloggen kunnen dus niet gebruikt
/// worden om een passkey toe te voegen, en omgekeerd.
/// </para>
/// </summary>
public class PasskeyCeremonyState(IDataProtectionProvider dataProtectionProvider)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    /// <summary>Bewaart de options voor deze stap (overschrijft een vorige poging).</summary>
    public void Save(HttpContext httpContext, PasskeyCeremony ceremony, string optionsJson)
    {
        var protectedValue = Protector(ceremony).Protect(optionsJson, Lifetime);
        httpContext.Response.Cookies.Append(CookieName(ceremony), protectedValue, new CookieOptions
        {
            HttpOnly = true,                         // niet leesbaar vanuit JavaScript
            Secure = httpContext.Request.IsHttps,
            SameSite = SameSiteMode.Strict,          // enkel bij requests vanaf onze eigen pagina
            Path = "/oauth2",
            MaxAge = Lifetime,
            IsEssential = true
        });
    }

    /// <summary>
    /// Haalt de options op en verwijdert de cookie meteen (één poging per challenge).
    /// <c>null</c> als er geen geldige (of een verlopen) cookie is.
    /// </summary>
    public string? Take(HttpContext httpContext, PasskeyCeremony ceremony)
    {
        var name = CookieName(ceremony);
        if (!httpContext.Request.Cookies.TryGetValue(name, out var protectedValue) || string.IsNullOrEmpty(protectedValue))
        {
            return null;
        }

        httpContext.Response.Cookies.Delete(name, new CookieOptions { Path = "/oauth2" });
        try
        {
            return Protector(ceremony).Unprotect(protectedValue);
        }
        catch (CryptographicException)
        {
            return null; // aangepast, van een andere stap of verlopen
        }
    }

    private ITimeLimitedDataProtector Protector(PasskeyCeremony ceremony) =>
        dataProtectionProvider.CreateProtector("KampConnect.Identity.Passkey", ceremony.ToString())
            .ToTimeLimitedDataProtector();

    private static string CookieName(PasskeyCeremony ceremony) => $".KampConnect.Passkey.{ceremony}";
}
