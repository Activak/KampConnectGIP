using KampConnect.Camp.Data.Entity.Camps;

namespace KampConnect.Camp.Data.Interface.Repository;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

public interface ICampRepository
{
    public Task<Camp?> GetCampByIdAsync(Guid campId, CancellationToken ct = default);

    public Task<List<Camp>> GetCampsByTenantIdAsync(int tenantId, CancellationToken ct = default);

    // Eén pagina kampen van een organisatie, optioneel enkel die waar de ouder een actief kind in heeft
    public Task<(List<Camp> Camps, int TotalCount)> GetCampsPageAsync(int tenantId, Guid? guardianUserId, CampStatus? status, int page, int pageSize, CancellationToken ct = default);

    // Heeft deze ouder een actief kind in dit kamp?
    public Task<bool> GuardianHasAccessAsync(Guid campId, Guid guardianUserId, CancellationToken ct = default);

    public void Add(Camp camp);

    public void AddStatusHistory(CampStatusHistory history);

    public void Remove(Camp camp);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
