using System;
using KampConnect.Identity.Data.Entity.Users;

namespace KampConnect.Identity.Data.Interface.Repository;

/// <summary>Toegang tot de passkeys van gebruikers (tabel users.sec_user_passkey).</summary>
public interface IUserPasskeyRepository
{
    /// <summary>Heeft deze gebruiker minstens één passkey?</summary>
    Task<bool> UserHasPasskeyAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Alle credential-id's van een gebruiker. <b>Read-only</b>: wordt gebruikt zodat de browser
    /// geen tweede passkey aanmaakt op een toestel dat er al een heeft.
    /// </summary>
    Task<List<byte[]>> GetCredentialIdsByUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Haalt een passkey op via zijn credential-id. <b>Tracked</b>: de login past sign_count en last_used aan.
    /// </summary>
    Task<UserPasskey?> GetByCredentialIdAsync(byte[] credentialId, CancellationToken ct = default);

    /// <summary>Bestaat dit credential-id al (bij eender welke gebruiker)?</summary>
    Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken ct = default);

    /// <summary>Voegt een nieuwe passkey toe (pas in de database na SaveChangesAsync).</summary>
    void Add(UserPasskey passkey);

    /// <summary>Bewaart alle openstaande wijzigingen in één transactie (gedeelde scoped DbContext).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);
}
