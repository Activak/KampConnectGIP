using KampConnect.Identity.Business.Contracts.ClassTypes;

namespace KampConnect.Identity.Business.Contracts.Interfaces;

/// <summary>
/// Passkeys (WebAuthn): toevoegen aan een account en ermee inloggen.
/// <para>Beide gebeuren in twee stappen:</para>
/// <list type="number">
/// <item>"Begin": de server maakt options met een willekeurige challenge (JSON voor de browser).</item>
/// <item>De browser laat het toestel de challenge ondertekenen (navigator.credentials.create/get).</item>
/// <item>"Complete": de server controleert het antwoord tegen de <b>originele</b> options.</item>
/// </list>
/// De aanroeper (de Service-laag) moet de options tussen beide stappen veilig bewaren:
/// de browser mag ze niet kunnen aanpassen. Alles gaat als JSON-string over de grens van deze
/// interface, zodat de Service-laag de WebAuthn-library niet hoeft te kennen.
/// </summary>
public interface IPasskeyService
{
    /// <summary>Heeft de gebruiker al een passkey? (dan vragen we na het inloggen niet meer om er een toe te voegen)</summary>
    Task<bool> HasPasskeyAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Stap 1 van het toevoegen: options voor navigator.credentials.create().
    /// Geeft <c>null</c> als de gebruiker niet bestaat.
    /// </summary>
    Task<string?> BeginRegistrationAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Stap 3 van het toevoegen: controleert het antwoord van het toestel en bewaart de passkey.</summary>
    /// <param name="userId">De ingelogde gebruiker; moet dezelfde zijn als in <paramref name="optionsJson"/>.</param>
    /// <param name="optionsJson">De options uit <see cref="BeginRegistrationAsync"/>.</param>
    /// <param name="attestationResponseJson">Het antwoord van de browser (PublicKeyCredential als JSON).</param>
    Task<PasskeyRegistrationResult> CompleteRegistrationAsync(
        Guid userId, string optionsJson, string attestationResponseJson, CancellationToken ct = default);

    /// <summary>
    /// Stap 1 van het inloggen: options voor navigator.credentials.get().
    /// Zonder lijst van toegelaten passkeys: de gebruiker hoeft zijn e-mailadres niet te typen,
    /// het toestel toont zelf de passkeys voor dit domein.
    /// </summary>
    string BeginLogin();

    /// <summary>
    /// Stap 3 van het inloggen: controleert de handtekening en past dezelfde accountregels toe als
    /// bij inloggen met een wachtwoord (vergrendeld, inactief, e-mail bevestigd).
    /// Elke poging wordt gelogd in users.sec_login_attempt.
    /// </summary>
    Task<LoginResult> CompleteLoginAsync(
        string optionsJson, string assertionResponseJson, string? ipAddress, CancellationToken ct = default);
}
