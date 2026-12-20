namespace KampConnect.Camp.Data.Interface.Repository;

public interface IUserSnapshotRepository
{
    // Weergavenamen uit het read model, per user_id (ontbrekende users zitten er niet in)
    public Task<Dictionary<Guid, string>> GetDisplayNamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default);
}
