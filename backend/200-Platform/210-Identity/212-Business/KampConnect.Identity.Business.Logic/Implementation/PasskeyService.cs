using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Contracts.Interfaces;
using KampConnect.Identity.Data.Entity.Users;
using KampConnect.Identity.Data.Interface.Repository;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampConnect.Identity.Business.Logic.Implementation;

/// <summary>
/// Passkeys toevoegen en ermee inloggen, met de library Fido2NetLib.
/// <para>
/// De cryptografie (handtekening, challenge, origin en RP ID controleren) doet de library.
/// Deze klasse doet de rest: de juiste options maken, passkeys opslaan/opzoeken en dezelfde
/// accountregels toepassen als <see cref="LoginService"/>.
/// </para>
/// <para>
/// User verification is <b>verplicht</b> (vingerafdruk, gezicht of pincode op het toestel):
/// een passkey vervangt het wachtwoord, dus "het toestel hebben" alleen mag niet volstaan.
/// </para>
/// </summary>
public class PasskeyService(
    IFido2 fido2,
    IUserRepository userRepository,
    IUserPasskeyRepository passkeyRepository,
    IOptions<KampConnectIdentitySettings> options,
    ILogger<PasskeyService> logger) : IPasskeyService
{
    private readonly KampConnectIdentitySettings _settings = options.Value;

    public Task<bool> HasPasskeyAsync(Guid userId, CancellationToken ct = default) =>
        passkeyRepository.UserHasPasskeyAsync(userId, ct);

    #region Registratie

    public async Task<string?> BeginRegistrationAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepository.GetByIdAsync(userId, ct);
        if (user is null)
        {
            return null;
        }

        // Passkeys die de gebruiker al heeft: het toestel weigert dan een tweede op hetzelfde toestel.
        var existing = await passkeyRepository.GetCredentialIdsByUserAsync(userId, ct);

        var createOptions = fido2.RequestNewCredential(new RequestNewCredentialParams
        {
            User = new Fido2User
            {
                Id = UserHandle(userId),                  // geen e-mail: de user handle hoort geen persoonsgegevens te bevatten
                Name = user.email ?? user.username ?? userId.ToString(),
                DisplayName = user.email ?? user.username ?? userId.ToString()
            },
            ExcludeCredentials = existing.Select(id => new PublicKeyCredentialDescriptor(id)).ToList(),
            AuthenticatorSelection = new AuthenticatorSelection
            {
                // "Discoverable" credential: het toestel onthoudt de gebruiker, zodat inloggen
                // kan zonder eerst het e-mailadres te typen.
                ResidentKey = ResidentKeyRequirement.Required,
                UserVerification = UserVerificationRequirement.Required
            },
            // We vragen geen attestation (bewijs van het merk van het toestel): niet nodig en privacyvriendelijker.
            AttestationPreference = AttestationConveyancePreference.None
        });

        return createOptions.ToJson();
    }

    public async Task<PasskeyRegistrationResult> CompleteRegistrationAsync(
        Guid userId, string optionsJson, string attestationResponseJson, CancellationToken ct = default)
    {
        var createOptions = TryParse(() => CredentialCreateOptions.FromJson(optionsJson));
        var response = TryParse(() => JsonSerializer.Deserialize<AuthenticatorAttestationRawResponse>(attestationResponseJson));

        // De options moeten voor DEZE gebruiker gemaakt zijn (anders kan je een passkey bij een ander account steken).
        if (createOptions is null || response is null || !createOptions.User.Id.AsSpan().SequenceEqual(UserHandle(userId)))
        {
            return PasskeyRegistrationResult.Fail(PasskeyRegistrationError.InvalidResponse);
        }

        RegisteredPublicKeyCredential credential;
        try
        {
            credential = await fido2.MakeNewCredentialAsync(new MakeNewCredentialParams
            {
                AttestationResponse = response,
                OriginalOptions = createOptions,
                IsCredentialIdUniqueToUserCallback = async (args, token) =>
                    !await passkeyRepository.CredentialIdExistsAsync(args.CredentialId, token)
            }, ct);
        }
        catch (Fido2VerificationException ex)
        {
            // Bv. "Credential ID is not unique", verkeerde origin, challenge die niet klopt …
            logger.LogInformation("Passkey registreren mislukt voor gebruiker {UserId}: {Reason}", userId, ex.Message);
            return await passkeyRepository.CredentialIdExistsAsync(response.RawId, ct)
                ? PasskeyRegistrationResult.Fail(PasskeyRegistrationError.AlreadyRegistered)
                : PasskeyRegistrationResult.Fail(PasskeyRegistrationError.InvalidResponse);
        }

        var now = DateTime.UtcNow;
        passkeyRepository.Add(new UserPasskey
        {
            user_id = userId,
            credential_id = credential.Id,
            public_key = credential.PublicKey,
            sign_count = credential.SignCount,
            aaguid = credential.AaGuid,
            transports = credential.Transports is { Length: > 0 } t
                ? string.Join(",", t.Select(x => x.ToEnumMemberValue()))
                : null,
            is_backup_eligible = credential.IsBackupEligible,
            is_backed_up = credential.IsBackedUp,
            name = $"Passkey van {now:dd/MM/yyyy}",
            creation_timestamp = now
        });
        await passkeyRepository.SaveChangesAsync(ct);

        logger.LogInformation("Passkey toegevoegd voor gebruiker {UserId}", userId);
        return PasskeyRegistrationResult.Success();
    }

    #endregion

    #region Inloggen

    public string BeginLogin() =>
        fido2.GetAssertionOptions(new GetAssertionOptionsParams
        {
            AllowedCredentials = [],                              // leeg = het toestel kiest zelf (geen e-mail nodig)
            UserVerification = UserVerificationRequirement.Required
        }).ToJson();

    public async Task<LoginResult> CompleteLoginAsync(
        string optionsJson, string assertionResponseJson, string? ipAddress, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var assertionOptions = TryParse(() => AssertionOptions.FromJson(optionsJson));
        var response = TryParse(() => JsonSerializer.Deserialize<AuthenticatorAssertionRawResponse>(assertionResponseJson));
        if (assertionOptions is null || response is null)
        {
            return await FailAsync(null, ipAddress, LoginFailure.InvalidCredentials, "passkey_invalid", now, ct);
        }

        // 1. Welke passkey? (via het credential-id dat het toestel meestuurt)
        var passkey = await passkeyRepository.GetByCredentialIdAsync(response.RawId, ct);
        var user = passkey is null ? null : await userRepository.GetByIdAsync(passkey.user_id, ct);
        if (passkey is null || user is null)
        {
            // Bv. een passkey die nog op het toestel staat, maar die wij niet (meer) kennen.
            return await FailAsync(null, ipAddress, LoginFailure.InvalidCredentials, "passkey_unknown", now, ct);
        }

        // 2. Handtekening controleren (ook challenge, origin, RP ID, user verification en de teller).
        //    Eerst dit, pas daarna de accountstatus: zo leert niemand iets over een account
        //    zonder de passkey echt te bezitten.
        VerifyAssertionResult verified;
        try
        {
            verified = await fido2.MakeAssertionAsync(new MakeAssertionParams
            {
                AssertionResponse = response,
                OriginalOptions = assertionOptions,
                StoredPublicKey = passkey.public_key,
                StoredSignatureCounter = (uint)passkey.sign_count,
                // De user handle die het toestel stuurt, moet bij de eigenaar van de passkey horen.
                IsUserHandleOwnerOfCredentialIdCallback = (args, _) =>
                    Task.FromResult(args.UserHandle.AsSpan().SequenceEqual(UserHandle(passkey.user_id)))
            }, ct);
        }
        catch (Fido2VerificationException ex)
        {
            logger.LogWarning("Passkey-login mislukt voor gebruiker {UserId}: {Reason}", user.user_id, ex.Message);
            return await FailAsync(user, ipAddress, LoginFailure.InvalidCredentials, "passkey_invalid", now, ct);
        }

        // 3. Dezelfde accountregels als bij een wachtwoord (zie LoginService).
        if (user.locked_until is { } lockedUntil && lockedUntil > now)
        {
            return await FailAsync(user, ipAddress, LoginFailure.LockedOut, "locked_out", now, ct, lockedUntil);
        }
        if (!user.is_active)
        {
            return await FailAsync(user, ipAddress, LoginFailure.Inactive, "inactive", now, ct);
        }
        if (_settings.RequireVerifiedEmail && user.email_verified_timestamp is null)
        {
            return await FailAsync(user, ipAddress, LoginFailure.EmailNotVerified, "email_not_verified", now, ct);
        }

        // 4. Geslaagd: teller van het toestel en tijdstippen bijwerken.
        passkey.sign_count = verified.SignCount;
        passkey.is_backed_up = verified.IsBackedUp;
        passkey.last_used = now;
        passkey.modification_timestamp = now;

        user.failed_login_count = 0;
        user.last_login = now;
        user.modification_timestamp = now;

        userRepository.AddLoginAttempt(NewAttempt(user, ipAddress, true, null, now));
        await userRepository.SaveChangesAsync(ct);

        logger.LogInformation("Gebruiker {UserId} ingelogd met een passkey", user.user_id);
        return LoginResult.Success(user.user_id);
    }

    private async Task<LoginResult> FailAsync(
        User? user, string? ipAddress, LoginFailure failure, string reason,
        DateTime now, CancellationToken ct, DateTime? lockedUntil = null)
    {
        userRepository.AddLoginAttempt(NewAttempt(user, ipAddress, false, reason, now));
        await userRepository.SaveChangesAsync(ct);

        logger.LogInformation("Passkey-login mislukt ({Reason}) voor gebruiker {UserId}", reason, user?.user_id);
        return LoginResult.Fail(failure, lockedUntil);
    }

    private static LoginAttempt NewAttempt(User? user, string? ip, bool success, string? reason, DateTime now) => new()
    {
        user_id = user?.user_id,
        attempted_username = Truncate(user?.email, 100),
        ip_address = Truncate(ip, 45),
        is_successful = success,
        failure_reason = reason,
        creation_timestamp = now
    };

    #endregion

    #region Helpers

    /// <summary>De WebAuthn "user handle" van een gebruiker: de 16 bytes van zijn user_id.</summary>
    internal static byte[] UserHandle(Guid userId) => userId.ToByteArray();

    /// <summary>JSON van buitenaf inlezen: bij ongeldige invoer <c>null</c> in plaats van een exception.</summary>
    private static T? TryParse<T>(Func<T?> parse) where T : class
    {
        try
        {
            return parse();
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string? Truncate(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max];

    #endregion
}
