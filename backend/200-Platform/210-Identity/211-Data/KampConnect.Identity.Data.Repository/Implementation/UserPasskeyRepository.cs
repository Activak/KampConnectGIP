using System;
using KampConnect.Identity.Data.Context.Implentation;
using KampConnect.Identity.Data.Entity.Users;
using KampConnect.Identity.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Identity.Data.Repository.Implementation;

/// <summary>EF Core-implementatie van <see cref="IUserPasskeyRepository"/>. Enkel queries, geen regels.</summary>
public class UserPasskeyRepository(KampConnectIdentityDbContext dbContext) : IUserPasskeyRepository
{
    public Task<bool> UserHasPasskeyAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.UserPasskeys.AnyAsync(p => p.user_id == userId, ct);

    public Task<List<byte[]>> GetCredentialIdsByUserAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.UserPasskeys
            .AsNoTracking()
            .Where(p => p.user_id == userId)
            .Select(p => p.credential_id)
            .ToListAsync(ct);

    // byte[] vergelijken met == wordt door EF Core vertaald naar een vergelijking in SQL (varbinary).
    public Task<UserPasskey?> GetByCredentialIdAsync(byte[] credentialId, CancellationToken ct = default) =>
        dbContext.UserPasskeys.FirstOrDefaultAsync(p => p.credential_id == credentialId, ct);

    public Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken ct = default) =>
        dbContext.UserPasskeys.AnyAsync(p => p.credential_id == credentialId, ct);

    public void Add(UserPasskey passkey) => dbContext.UserPasskeys.Add(passkey);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
