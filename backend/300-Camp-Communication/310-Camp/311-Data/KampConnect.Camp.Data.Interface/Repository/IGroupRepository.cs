using KampConnect.Camp.Data.Entity.Groups;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface IGroupRepository
{
    public Task<List<Group>> GetGroupsByCampIdAsync(Guid campId, CancellationToken ct = default);

    public Task<Group?> GetGroupByIdAsync(Guid campId, Guid groupId, CancellationToken ct = default);

    public Task<bool> HasActiveParticipantsAsync(Guid groupId, CancellationToken ct = default);

    public void Add(Group group);

    public void Remove(Group group);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
