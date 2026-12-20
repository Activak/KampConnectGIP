using KampConnect.Camp.Data.Entity.Participants;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface IParticipantRepository
{
    // Actieve deelnemers van een kamp, optioneel gefilterd op groep
    public Task<List<Participant>> GetActiveParticipantsByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default);

    // Deelnemer inclusief guardian scopes
    public Task<Participant?> GetParticipantByIdAsync(Guid campId, Guid participantId, CancellationToken ct = default);

    public Task<bool> IsActiveParticipantAsync(Guid campId, Guid childUserId, CancellationToken ct = default);

    public void Add(Participant participant);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
