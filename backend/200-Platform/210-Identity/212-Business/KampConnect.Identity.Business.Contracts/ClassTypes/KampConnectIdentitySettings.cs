namespace KampConnect.Identity.Business.Contracts.ClassTypes;

/// <summary>
/// Instellingen van de Identity-service (sectie "Identity" in appsettings.json).
/// Wordt in Program.cs gekoppeld via services.Configure&lt;KampConnectIdentitySettings&gt;(...)
/// en in de logica gebruikt via IOptions&lt;KampConnectIdentitySettings&gt;.
/// <para>
/// Bewust niet "IdentityOptions" genoemd: die naam bestaat al in Microsoft.AspNetCore.Identity.
/// </para>
/// </summary>
public class KampConnectIdentitySettings
{
    public const string SectionName = "Identity";

    /// <summary>
    /// Publieke URL van de authorization server (bv. https://auth.kampconnect.be).
    /// Leeg laten = OpenIddict leidt hem af uit het request (handig lokaal).
    /// Instellen zodra de service achter de gateway draait, anders klopt "iss" in de tokens niet.
    /// </summary>
    public string? Issuer { get; set; }

    /// <summary>
    /// Audience ("aud") die in elk access token komt. De andere services controleren deze waarde,
    /// zodat een token van een andere uitgever niet aanvaard wordt.
    /// </summary>
    public string ApiAudience { get; set; } = "kampconnect-api";

    /// <summary>Moet het e-mailadres bevestigd zijn voor je kan inloggen?</summary>
    public bool RequireVerifiedEmail { get; set; } = true;

    /// <summary>Aantal mislukte pogingen na elkaar vóór het account tijdelijk vergrendeld wordt.</summary>
    public int MaxFailedLoginAttempts { get; set; } = 5;

    /// <summary>Hoelang een account vergrendeld blijft (minuten).</summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>Minimale wachtwoordlengte (spec: 12).</summary>
    public int MinimumPasswordLength { get; set; } = 12;

    /// <summary>Geldigheid van de link in de verificatiemail (uren).</summary>
    public int EmailVerificationLifetimeHours { get; set; } = 24;

    /// <summary>Geldigheid van de link in de herstelmail (minuten).</summary>
    public int PasswordResetLifetimeMinutes { get; set; } = 60;

    /// <summary>
    /// Link in de verificatiemail. {0} wordt vervangen door het token.
    /// De frontend (web/app) opent deze link en roept POST /api/account/verify-email aan.
    /// </summary>
    public string EmailVerificationUrl { get; set; } = "https://kampconnect.be/verify-email?token={0}";

    /// <summary>Link in de herstelmail. {0} wordt vervangen door het token.</summary>
    public string PasswordResetUrl { get; set; } = "https://kampconnect.be/reset-password?token={0}";

    /// <summary>Geldigheid van een tenant-uitnodiging (dagen).</summary>
    public int InvitationLifetimeDays { get; set; } = 7;

    /// <summary>
    /// Link in de uitnodigingsmail. {0} wordt vervangen door het token.
    /// De frontend toont de uitnodiging (GET /api/invitations/by-token) en laat de gebruiker
    /// aanvaarden (inloggen of registreren) of weigeren.
    /// </summary>
    public string InvitationUrl { get; set; } = "https://kampconnect.be/invitation?token={0}";

    /// <summary>
    /// Organisaties op hun eigen subdomein: adres van een organisatie, {0} = slug
    /// (bv. "https://{0}.staging.kampconnect.be"). Leeg = uit. Voor elke organisatie worden dan
    /// {adres}/signin-oidc en {adres}/signout-callback-oidc als redirect-URI's van
    /// <see cref="TenantSubdomainClientId"/> geregistreerd.
    /// </summary>
    public string? TenantSubdomainUrl { get; set; }

    /// <summary>Client (webapp) die per organisatie-subdomein redirect-URI's krijgt.</summary>
    public string TenantSubdomainClientId { get; set; } = "kampconnect-dashboard";

    /// <summary>Instellingen voor inloggen met passkeys (sectie "Identity:Passkeys").</summary>
    public PasskeySettings Passkeys { get; set; } = new();
}

/// <summary>
/// Instellingen voor passkeys (WebAuthn).
/// <para>
/// Een passkey is gebonden aan de <see cref="RpId"/> (een domein). Wijzig je die later, dan werken
/// de bestaande passkeys niet meer: kies hem dus één keer. Leeg = de host van
/// <see cref="KampConnectIdentitySettings.Issuer"/> (bv. auth.staging.kampconnect.be).
/// </para>
/// </summary>
public class PasskeySettings
{
    /// <summary>
    /// Domein waaraan de passkeys gebonden zijn (bv. "staging.kampconnect.be" of "localhost").
    /// Moet gelijk zijn aan de host van de loginpagina of een bovenliggend domein ervan.
    /// </summary>
    public string? RpId { get; set; }

    /// <summary>Naam die de browser/het toestel toont bij het aanmaken van de passkey.</summary>
    public string RpName { get; set; } = "KampConnect";

    /// <summary>
    /// Adressen (scheme + host + poort) van waar de passkey-requests mogen komen,
    /// bv. "https://auth.staging.kampconnect.be". Leeg = het adres van de Issuer.
    /// </summary>
    public List<string> Origins { get; set; } = [];
}
