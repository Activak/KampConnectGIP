using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Groups;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class GroupRepository(KampConnectCampDbContext dbContext) : IGroupRepository
{
    public Task<List<Group>> GetGroupsByCampIdAsync(Guid campId, CancellationToken ct = default) =>
        dbContext.Groups
            .AsNoTracking()
            .Where(g => g.camp_id == campId)
            .OrderBy(g => g.name)
            .ToListAsync(ct);

    public Task<Group?> GetGroupByIdAsync(Guid campId, Guid groupId, CancellationToken ct = default) =>
        dbContext.Groups.FirstOrDefaultAsync(g => g.camp_id == campId && g.group_id == groupId, ct);

    public Task<bool> HasActiveParticipantsAsync(Guid groupId, CancellationToken ct = default) =>
        dbContext.Participants.AnyAsync(p => p.group_id == groupId && p.is_active, ct);

    public void Add(Group group) => dbContext.Groups.Add(group);

    public void Remove(Group group) => dbContext.Groups.Remove(group);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
