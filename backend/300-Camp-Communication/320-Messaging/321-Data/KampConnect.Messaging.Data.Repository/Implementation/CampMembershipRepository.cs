using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Data.Entity.Memberships;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Messaging.Data.Repository.Implementation;

public class CampMembershipRepository(KampConnectMessagingDbContext context) : ICampMembershipRepository
{
    public Task<CampStaff?> GetStaffAsync(Guid staffAssignmentId, CancellationToken ct = default) =>
        context.CampStaff.FirstOrDefaultAsync(s => s.staff_assignment_id == staffAssignmentId, ct);

    public Task<CampParticipant?> GetParticipantAsync(Guid participantId, CancellationToken ct = default) =>
        context.CampParticipants.FirstOrDefaultAsync(p => p.participant_id == participantId, ct);

    public Task<CampGuardian?> GetGuardianAsync(Guid participantId, Guid guardianUserId, CancellationToken ct = default) =>
        context.CampGuardians.FirstOrDefaultAsync(g => g.participant_id == participantId && g.guardian_user_id == guardianUserId, ct);

    public Task<List<CampStaff>> GetActiveStaffByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        context.CampStaff.AsNoTracking()
            .Where(s => s.tenant_id == tenantId && s.camp_id == campId && s.is_active)
            .ToListAsync(ct);

    public Task<List<CampParticipant>> GetActiveParticipantsByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        context.CampParticipants.AsNoTracking()
            .Where(p => p.tenant_id == tenantId && p.camp_id == campId && p.is_active)
            .ToListAsync(ct);

    public Task<List<CampGuardian>> GetGuardiansByCampIdAsync(int tenantId, Guid campId, CancellationToken ct = default) =>
        context.CampGuardians.AsNoTracking()
            .Where(g => g.tenant_id == tenantId && g.camp_id == campId)
            .ToListAsync(ct);

    public Task<List<Guid>> GetCampIdsByUserIdAsync(int tenantId, Guid userId, CancellationToken ct = default)
    {
        var asStaff = context.CampStaff
            .Where(s => s.tenant_id == tenantId && s.staff_user_id == userId && s.is_active)
            .Select(s => s.camp_id);

        // Een ouder telt enkel mee zolang het kind nog ingeschreven is
        var asGuardian = context.CampGuardians
            .Where(g => g.tenant_id == tenantId && g.guardian_user_id == userId
                        && context.CampParticipants.Any(p => p.participant_id == g.participant_id && p.is_active))
            .Select(g => g.camp_id);

        return asStaff.Union(asGuardian).ToListAsync(ct);
    }

    public void AddStaff(CampStaff staff) => context.CampStaff.Add(staff);

    public void AddParticipant(CampParticipant participant) => context.CampParticipants.Add(participant);

    public void AddGuardian(CampGuardian guardian) => context.CampGuardians.Add(guardian);
}
