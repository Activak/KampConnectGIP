using KampConnect.Messaging.Business.Contracts.Requests;

namespace KampConnect.Messaging.Business.Contracts.Interfaces;

/// <summary>
/// Houdt groepsgesprekken en hun deelnemers gelijk met Camp. Elke methode is idempotent
/// (via eventId) en de events mogen in eender welke volgorde aankomen.
/// </summary>
public interface IConversationProvisioningService
{
    public Task ProvisionGroupConversationAsync(Guid eventId, GroupConversationCreate request, CancellationToken ct = default);

    public Task AssignStaffAsync(Guid eventId, StaffAssign request, CancellationToken ct = default);

    public Task RevokeStaffAsync(Guid eventId, StaffRevoke request, CancellationToken ct = default);

    public Task AddParticipantAsync(Guid eventId, ParticipantAdd request, CancellationToken ct = default);

    public Task MoveParticipantAsync(Guid eventId, ParticipantMove request, CancellationToken ct = default);

    public Task RemoveParticipantAsync(Guid eventId, ParticipantRemove request, CancellationToken ct = default);

    public Task ApproveGuardianAsync(Guid eventId, GuardianApprove request, CancellationToken ct = default);
}
