using KampConnect.Camp.Data.Context.Implementation;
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
}
