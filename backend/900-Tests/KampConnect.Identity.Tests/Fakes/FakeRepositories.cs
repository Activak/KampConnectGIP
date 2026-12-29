using KampConnect.Identity.Data.Entity.Users;
using KampConnect.Identity.Data.Interface.Repository;

namespace KampConnect.Identity.Tests.Fakes;

// Eenvoudige in-memory opslag gedeeld door de fake repositories
public class FakeStore
{
    public List<User> Users { get; } = [];
    public List<UserPasskey> Passkeys { get; } = [];
    public List<LoginAttempt> LoginAttempts { get; } = [];
    public int SaveCount { get; set; }

    public User AddUser(string email = "leiding@kampconnect.be")
    {
        var user = new User
        {
            user_id = Guid.NewGuid(),
            email = email,
            email_normalized = email.ToUpperInvariant(),
            email_verified_timestamp = DateTime.UtcNow,
            is_active = true,
            failed_login_count = 0,
            creation_timestamp = DateTime.UtcNow
        };
        Users.Add(user);
        return user;
    }
}

public class FakeUserRepository(FakeStore store) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(store.Users.FirstOrDefault(u => u.user_id == userId));

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(store.Users.FirstOrDefault(u => u.email_normalized == normalizedEmail));

    public Task<User?> GetByIdWithRolesAsync(Guid userId, CancellationToken ct = default) => GetByIdAsync(userId, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(store.Users.Any(u => u.email_normalized == normalizedEmail));

    public void Add(User user) => store.Users.Add(user);

    public void AddLoginAttempt(LoginAttempt attempt) => store.LoginAttempts.Add(attempt);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public class FakeUserPasskeyRepository(FakeStore store) : IUserPasskeyRepository
{
    public Task<bool> UserHasPasskeyAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(store.Passkeys.Any(p => p.user_id == userId));

    public Task<List<byte[]>> GetCredentialIdsByUserAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(store.Passkeys.Where(p => p.user_id == userId).Select(p => p.credential_id).ToList());

    public Task<UserPasskey?> GetByCredentialIdAsync(byte[] credentialId, CancellationToken ct = default) =>
        Task.FromResult(store.Passkeys.FirstOrDefault(p => p.credential_id.SequenceEqual(credentialId)));

    public Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken ct = default) =>
        Task.FromResult(store.Passkeys.Any(p => p.credential_id.SequenceEqual(credentialId)));

    public void Add(UserPasskey passkey) => store.Passkeys.Add(passkey);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}
