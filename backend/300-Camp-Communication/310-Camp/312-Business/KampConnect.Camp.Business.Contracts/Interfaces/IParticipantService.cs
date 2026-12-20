using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

public interface IParticipantService
{
    public Task<ParticipantResult> GetParticipantsAsync(CampUserContext user, Guid campId, Guid? groupId, CancellationToken ct = default);

    public Task<ParticipantResult> AddParticipantAsync(CampUserContext user, Guid campId, ParticipantCreate request, CancellationToken ct = default);

    public Task<ParticipantResult> MoveParticipantAsync(CampUserContext user, Guid campId, Guid participantId, ParticipantMove request, CancellationToken ct = default);

    public Task<ParticipantResult> RemoveParticipantAsync(CampUserContext user, Guid campId, Guid participantId, CancellationToken ct = default);
}
