using KampConnect.Messaging.Data.Entity.Memberships;

namespace KampConnect.Messaging.Data.Interface.Repository;

/// <summary>Read model van wie bij welk kamp en welke groep hoort.</summary>
public interface ICampMembershipRepository
{
    public Task<CampStaff?> GetStaffAsync(Guid staffAssignmentId, CancellationToken ct = default);

    public Task<CampParticipant?> GetParticipantAsync(Guid participantId, CancellationToken ct = default);

    public Task<CampGuardian?> GetGuardianAsync(Guid participantId, Guid guardianUserId, CancellationToken ct = default);

    public Task<List<CampStaff>> GetActiveStaffByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default);

    public Task<List<CampParticipant>> GetActiveParticipantsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default);

    public Task<List<CampGuardian>> GetGuardiansByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default);

    /// <summary>Kampen waar de gebruiker nu leiding is of een ingeschreven kind heeft.</summary>
    public Task<List<Guid>> GetCampIdsByUserIdAsync(int tenantId, Guid userId, CancellationToken ct = default);

    public void AddStaff(CampStaff staff);

    public void AddParticipant(CampParticipant participant);

    public void AddGuardian(CampGuardian guardian);
}
