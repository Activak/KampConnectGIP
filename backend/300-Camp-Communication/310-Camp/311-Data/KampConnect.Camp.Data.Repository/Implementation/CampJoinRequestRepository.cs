using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Invitations;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class CampJoinRequestRepository(KampConnectCampDbContext dbContext) : ICampJoinRequestRepository
{
    public Task<List<CampJoinRequest>> GetJoinRequestsByCampIdAsync(Guid campId, JoinRequestStatus status, CancellationToken ct = default) =>
        dbContext.CampJoinRequests
            .AsNoTracking()
            .Where(r => r.camp_id == campId && r.status == status)
            .OrderBy(r => r.requested_at)
            .ToListAsync(ct);

    public Task<CampJoinRequest?> GetJoinRequestByIdAsync(Guid campId, Guid joinRequestId, CancellationToken ct = default) =>
        dbContext.CampJoinRequests.FirstOrDefaultAsync(r => r.camp_id == campId && r.join_request_id == joinRequestId, ct);

    public Task<bool> HasPendingRequestAsync(Guid campId, Guid childUserId, CancellationToken ct = default) =>
        dbContext.CampJoinRequests.AnyAsync(r => r.camp_id == campId && r.child_user_id == childUserId && r.status == JoinRequestStatus.pending, ct);

    public void Add(CampJoinRequest joinRequest) => dbContext.CampJoinRequests.Add(joinRequest);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
