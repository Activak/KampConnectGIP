using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface ICampJoinRequestRepository
{
    // Aanvragen van een kamp met deze status, oudste eerst
    public Task<List<CampJoinRequest>> GetJoinRequestsByCampIdAsync(Guid campId, JoinRequestStatus status, CancellationToken ct = default);

    public Task<CampJoinRequest?> GetJoinRequestByIdAsync(Guid campId, Guid joinRequestId, CancellationToken ct = default);

    public Task<bool> HasPendingRequestAsync(Guid campId, Guid childUserId, CancellationToken ct = default);

    public void Add(CampJoinRequest joinRequest);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
