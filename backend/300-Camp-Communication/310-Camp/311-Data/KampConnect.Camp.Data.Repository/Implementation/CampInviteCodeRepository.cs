using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Invitations;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class CampInviteCodeRepository(KampConnectCampDbContext dbContext) : ICampInviteCodeRepository
{
    public Task<List<CampInviteCode>> GetInviteCodesByCampIdAsync(Guid campId, CancellationToken ct = default) =>
        dbContext.CampInviteCodes
            .AsNoTracking()
            .Where(c => c.camp_id == campId)
            .OrderByDescending(c => c.created_at)
            .ToListAsync(ct);

    public Task<CampInviteCode?> GetInviteCodeByIdAsync(Guid campId, Guid inviteCodeId, CancellationToken ct = default) =>
        dbContext.CampInviteCodes.FirstOrDefaultAsync(c => c.camp_id == campId && c.invite_code_id == inviteCodeId, ct);

    public Task<List<CampInviteCode>> GetUnrevokedInviteCodesAsync(Guid campId, InviteCodePurpose purpose, CancellationToken ct = default) =>
        dbContext.CampInviteCodes
            .Where(c => c.camp_id == campId && c.purpose == purpose && c.revoked_at == null)
            .ToListAsync(ct);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        dbContext.CampInviteCodes.AnyAsync(c => c.code == code, ct);

    public Task<CampInviteCode?> GetInviteCodeByCodeAsync(string code, CancellationToken ct = default) =>
        dbContext.CampInviteCodes
            .AsNoTracking()
            .Include(c => c.Camp)
            .FirstOrDefaultAsync(c => c.code == code, ct);

    public async Task<bool> TryUseAsync(Guid inviteCodeId, CancellationToken ct = default)
    {
        var updated = await dbContext.CampInviteCodes
            .Where(c => c.invite_code_id == inviteCodeId && (c.max_uses == null || c.use_count < c.max_uses))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.use_count, c => c.use_count + 1), ct);

        return updated == 1;
    }

    public void Add(CampInviteCode inviteCode) => dbContext.CampInviteCodes.Add(inviteCode);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
