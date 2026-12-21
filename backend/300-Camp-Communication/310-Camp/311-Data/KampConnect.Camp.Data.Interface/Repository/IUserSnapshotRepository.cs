namespace KampConnect.Camp.Data.Interface.Repository;

public interface IUserSnapshotRepository
{
    // Weergavenamen uit het read model, per user_id (ontbrekende users zitten er niet in)
    public Task<Dictionary<Guid, string>> GetDisplayNamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default);

    // Naam bijwerken of toevoegen (bewaard bij de volgende SaveChanges van de DbContext)
    public Task UpsertAsync(Guid userId, string displayName, DateOnly? birthDate, DateTime now, CancellationToken ct = default);
}
