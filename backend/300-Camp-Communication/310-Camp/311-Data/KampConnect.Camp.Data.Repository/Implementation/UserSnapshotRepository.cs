using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Snapshots;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class UserSnapshotRepository(KampConnectCampDbContext dbContext) : IUserSnapshotRepository
{
    public async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await dbContext.UserSnapshots
            .AsNoTracking()
            .Where(u => ids.Contains(u.user_id))
            .ToDictionaryAsync(u => u.user_id, u => u.display_name, ct);
    }

    public async Task UpsertAsync(Guid userId, string displayName, DateOnly? birthDate, DateTime now, CancellationToken ct = default)
    {
        var snapshot = await dbContext.UserSnapshots.FirstOrDefaultAsync(u => u.user_id == userId, ct);
        if (snapshot is null)
        {
            dbContext.UserSnapshots.Add(new UserSnapshot
            {
                user_id = userId,
                display_name = displayName,
                birth_date = birthDate,
                is_active = true,
                updated_at = now
            });
            return;
        }

        snapshot.display_name = displayName;
        snapshot.birth_date = birthDate ?? snapshot.birth_date;
        snapshot.updated_at = now;
    }
}
