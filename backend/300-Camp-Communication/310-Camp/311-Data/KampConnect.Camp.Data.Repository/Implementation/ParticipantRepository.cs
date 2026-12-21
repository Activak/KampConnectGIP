using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class ParticipantRepository(KampConnectCampDbContext dbContext) : IParticipantRepository
{
    public Task<List<Participant>> GetActiveParticipantsByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default)
    {
        var query = dbContext.Participants
            .AsNoTracking()
            .Where(p => p.camp_id == campId && p.is_active);

        if (groupId is not null)
        {
            query = query.Where(p => p.group_id == groupId);
        }

        return query.OrderBy(p => p.joined_at).ToListAsync(ct);
    }

    public Task<Participant?> GetParticipantByIdAsync(Guid campId, Guid participantId, CancellationToken ct = default) =>
        dbContext.Participants
            .Include(p => p.GuardianScopes)
            .FirstOrDefaultAsync(p => p.camp_id == campId && p.participant_id == participantId, ct);

    public Task<bool> IsActiveParticipantAsync(Guid campId, Guid childUserId, CancellationToken ct = default) =>
        dbContext.Participants.AnyAsync(p => p.camp_id == campId && p.child_user_id == childUserId && p.is_active, ct);

    public Task<Participant?> GetActiveParticipantByChildAsync(Guid campId, Guid childUserId, CancellationToken ct = default) =>
        dbContext.Participants
            .Include(p => p.GuardianScopes)
            .FirstOrDefaultAsync(p => p.camp_id == campId && p.child_user_id == childUserId && p.is_active, ct);

    public void Add(Participant participant) => dbContext.Participants.Add(participant);

    public void AddGuardianScope(ParticipantGuardianScope scope) => dbContext.ParticipantGuardianScopes.Add(scope);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
