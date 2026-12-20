using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Camps;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class CampRepository(KampConnectCampDbContext dbContext) : ICampRepository
{
    public void Add(Entity.Camps.Camp camp) => dbContext.Camps.Add(camp);

    public void AddStatusHistory(CampStatusHistory history) => dbContext.CampStatusHistory.Add(history);

    public void Remove(Entity.Camps.Camp camp) => dbContext.Camps.Remove(camp);

    public Task<Entity.Camps.Camp?> GetCampByIdAsync(Guid campId, CancellationToken ct = default) =>
         dbContext.Camps.FirstOrDefaultAsync(c => c.camp_id == campId, ct);

    public Task<List<Entity.Camps.Camp>> GetCampsByTenantIdAsync(int tenantId, CancellationToken ct = default)
    {
        var query = dbContext.Camps
            .AsNoTracking()
            .Where(c => c.tenant_id == tenantId);
       
        return query.ToListAsync(ct);
    }

    public async Task<(List<Entity.Camps.Camp> Camps, int TotalCount)> GetCampsPageAsync(int tenantId, Guid? guardianUserId, CampStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = dbContext.Camps
            .AsNoTracking()
            .Where(c => c.tenant_id == tenantId);

        if (status is not null)
        {
            query = query.Where(c => c.status == status);
        }

        // Ouder: enkel kampen waar een van zijn kinderen actief aan deelneemt
        if (guardianUserId is not null)
        {
            query = query.Where(c => c.Participants.Any(p =>
                p.is_active &&
                p.GuardianScopes.Any(s => s.guardian_user_id == guardianUserId && s.is_active)));
        }

        var totalCount = await query.CountAsync(ct);

        var camps = await query
            .OrderByDescending(c => c.start_date)
            .ThenBy(c => c.name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (camps, totalCount);
    }

    public Task<bool> GuardianHasAccessAsync(Guid campId, Guid guardianUserId, CancellationToken ct = default) =>
        dbContext.ParticipantGuardianScopes.AnyAsync(s =>
            s.guardian_user_id == guardianUserId &&
            s.is_active &&
            s.Participant!.camp_id == campId &&
            s.Participant.is_active, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
