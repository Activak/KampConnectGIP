using KampConnect.Identity.Business.Contracts.Interfaces;
using KampConnect.Identity.Business.Logic.Implementation;
using KampConnect.Identity.Data.Entity.Users;
using Fido2NetLib;
using KampConnect.Identity.Business.Contracts.ClassTypes;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registratie van de Business-laag van de Identity-service.</summary>
public static class IdentityBusinessEx
{
    /// <summary>
    /// Registreert de services van Business.Logic.
    /// <para>
    /// Nog nodig van de Service-laag (want ze hangen af van infrastructuur):
    /// <see cref="IIdentityMailSender"/> en <see cref="ISessionRevoker"/>,
    /// en de instellingen via Configure&lt;KampConnectIdentitySettings&gt;.
    /// </para>
    /// </summary>
    public static IServiceCollection AddIdentityBusiness(this IServiceCollection services)
    {
        // PasswordHasher van ASP.NET Identity: PBKDF2 met salt en veel iteraties.
        // Singleton: bevat geen state per gebruiker.
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IUserClaimsService, UserClaimsService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITenantMembershipService, TenantMembershipService>();
        services.AddScoped<IInvitationService, InvitationService>();

        // Passkeys: Fido2NetLib doet de WebAuthn-controles. Singleton: enkel configuratie, geen state.
        services.AddSingleton<IFido2>(sp =>
            new Fido2(CreateFido2Configuration(sp.GetRequiredService<IOptions<KampConnectIdentitySettings>>().Value)));
        services.AddScoped<IPasskeyService, PasskeyService>();
        return services;
    }

    /// <summary>
    /// Zet onze instellingen om naar de configuratie van Fido2NetLib.
    /// Ontbreken RpId of Origins, dan worden ze afgeleid uit de Issuer
    /// (bv. https://auth.staging.kampconnect.be/ → RP ID "auth.staging.kampconnect.be").
    /// </summary>
    internal static Fido2Configuration CreateFido2Configuration(KampConnectIdentitySettings settings)
    {
        var passkeys = settings.Passkeys;
        Uri? issuer = Uri.TryCreate(settings.Issuer, UriKind.Absolute, out var parsed) ? parsed : null;

        var rpId = !string.IsNullOrWhiteSpace(passkeys.RpId) ? passkeys.RpId : issuer?.Host;
        var origins = passkeys.Origins.Count > 0
            ? passkeys.Origins
            : issuer is null ? [] : [issuer.GetLeftPart(UriPartial.Authority)];

        if (string.IsNullOrWhiteSpace(rpId) || origins.Count == 0)
        {
            throw new InvalidOperationException(
                "Passkeys: stel Identity:Issuer in, of Identity:Passkeys:RpId en Identity:Passkeys:Origins.");
        }

        return new Fido2Configuration
        {
            RPID = rpId,
            RPName = passkeys.RpName,
            Origins = origins.Select(o => o.TrimEnd('/')).ToHashSet(),
            Timeout = 120_000 // ms dat de browser wacht op de gebruiker
        };
    }
}
