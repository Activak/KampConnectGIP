using KampConnect.Camp.Data.Entity.Participants;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface IParticipantRepository
{
    // Actieve deelnemers van een kamp, optioneel gefilterd op groep
    public Task<List<Participant>> GetActiveParticipantsByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default);

    // Deelnemer inclusief guardian scopes
    public Task<Participant?> GetParticipantByIdAsync(Guid campId, Guid participantId, CancellationToken ct = default);

    public Task<bool> IsActiveParticipantAsync(Guid campId, Guid childUserId, CancellationToken ct = default);

    // Actieve deelname van een kind, inclusief guardian scopes (null = geen)
    public Task<Participant?> GetActiveParticipantByChildAsync(Guid campId, Guid childUserId, CancellationToken ct = default);

    public void Add(Participant participant);

    // Expliciet toevoegen: een nieuwe scope met een eigen Guid aan een getrackte collectie hangen
    // ziet EF anders als een bestaande rij (UPDATE i.p.v. INSERT)
    public void AddGuardianScope(ParticipantGuardianScope scope);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
