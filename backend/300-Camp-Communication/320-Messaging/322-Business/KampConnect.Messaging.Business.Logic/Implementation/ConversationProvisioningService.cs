using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Memberships;
using KampConnect.Messaging.Data.Entity.Messaging;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.Extensions.Logging;

namespace KampConnect.Messaging.Business.Logic.Implementation;

/// <summary>
/// Elk event past eerst het read model aan (leiding, kinderen, ouders). Daarna wordt opnieuw berekend
/// wie in de groepschats van dat kamp hoort. Zo maakt de volgorde van de events niet uit.
/// </summary>
public class ConversationProvisioningService(IProcessedEventRepository processedEventRepository,
                                             IConversationRepository conversationRepository,
                                             ICampMembershipRepository membershipRepository,
                                             IMessagingLock messagingLock,
                                             TimeProvider timeProvider,
                                             ILogger<ConversationProvisioningService> logger) : IConversationProvisioningService
{
    #region Groups
    public Task ProvisionGroupConversationAsync(Guid eventId, GroupConversationCreate request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.GroupCreated.v1", request.TenantId, request.CampId, async () =>
        {
            var conversations = await conversationRepository.GetGroupConversationsByCampIdAsync(request.TenantId, request.CampId, ct);

            // Zelfde groep in een ander bericht (nieuw eventId): geen tweede gesprek maken
            if (conversations.Any(c => c.group_id == request.GroupId))
            {
                return;
            }

            conversationRepository.AddConversation(new Conversation
            {
                conversation_id = Guid.NewGuid(),
                tenant_id = request.TenantId,
                conversation_type = ConversationType.group,
                conversation_audience = ConversationAudience.group_guardians,
                camp_id = request.CampId,
                group_id = request.GroupId,
                title = request.Title,
                created_at = UtcNow()
            });
        }, ct);
    #endregion

    #region Staff
    public Task AssignStaffAsync(Guid eventId, StaffAssign request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.StaffAssigned.v1", request.TenantId, request.CampId, async () =>
        {
            // Bestaat de rij al, dan kwam StaffRevoked eerst: ingetrokken blijft ingetrokken
            if (await membershipRepository.GetStaffAsync(request.StaffAssignmentId, ct) is null)
            {
                membershipRepository.AddStaff(new CampStaff
                {
                    staff_assignment_id = request.StaffAssignmentId,
                    tenant_id = request.TenantId,
                    camp_id = request.CampId,
                    group_id = request.GroupId,
                    staff_user_id = request.StaffUserId,
                    is_active = true
                });
            }
        }, ct);

    public Task RevokeStaffAsync(Guid eventId, StaffRevoke request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.StaffRevoked.v1", request.TenantId, request.CampId, async () =>
        {
            var staff = await membershipRepository.GetStaffAsync(request.StaffAssignmentId, ct);

            if (staff is not null)
            {
                staff.is_active = false;
                return;
            }

            // Nog niet gekend: inactief bewaren, zodat een late StaffAssigned geen toegang meer geeft
            membershipRepository.AddStaff(new CampStaff
            {
                staff_assignment_id = request.StaffAssignmentId,
                tenant_id = request.TenantId,
                camp_id = request.CampId,
                group_id = request.GroupId,
                staff_user_id = request.StaffUserId,
                is_active = false
            });
        }, ct);
    #endregion

    #region Participants
    public Task AddParticipantAsync(Guid eventId, ParticipantAdd request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.ParticipantAdded.v1", request.TenantId, request.CampId, async () =>
        {
            // Bestaat de rij al, dan kwam een recenter event (verplaatst of verwijderd) eerst
            if (await membershipRepository.GetParticipantAsync(request.ParticipantId, ct) is null)
            {
                membershipRepository.AddParticipant(new CampParticipant
                {
                    participant_id = request.ParticipantId,
                    tenant_id = request.TenantId,
                    camp_id = request.CampId,
                    group_id = request.GroupId,
                    child_user_id = request.ChildUserId,
                    is_active = true
                });
            }
        }, ct);

    public Task MoveParticipantAsync(Guid eventId, ParticipantMove request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.ParticipantMoved.v1", request.TenantId, request.CampId, async () =>
        {
            var participant = await membershipRepository.GetParticipantAsync(request.ParticipantId, ct);

            if (participant is null)
            {
                membershipRepository.AddParticipant(new CampParticipant
                {
                    participant_id = request.ParticipantId,
                    tenant_id = request.TenantId,
                    camp_id = request.CampId,
                    group_id = request.ToGroupId,
                    child_user_id = request.ChildUserId,
                    group_changed_at = request.MovedAt,
                    is_active = true
                });
                return;
            }

            // Een oudere verplaatsing die te laat aankomt, mag de laatste niet overschrijven
            if (participant.group_changed_at is null || participant.group_changed_at < request.MovedAt)
            {
                participant.group_id = request.ToGroupId;
                participant.group_changed_at = request.MovedAt;
            }
        }, ct);

    public Task RemoveParticipantAsync(Guid eventId, ParticipantRemove request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.ParticipantRemoved.v1", request.TenantId, request.CampId, async () =>
        {
            var participant = await membershipRepository.GetParticipantAsync(request.ParticipantId, ct);

            if (participant is not null)
            {
                participant.is_active = false;
                return;
            }

            membershipRepository.AddParticipant(new CampParticipant
            {
                participant_id = request.ParticipantId,
                tenant_id = request.TenantId,
                camp_id = request.CampId,
                group_id = request.GroupId,
                child_user_id = request.ChildUserId,
                is_active = false
            });
        }, ct);

    public Task ApproveGuardianAsync(Guid eventId, GuardianApprove request, CancellationToken ct = default) =>
        HandleOnceAsync(eventId, "camp.GuardianApproved.v1", request.TenantId, request.CampId, async () =>
        {
            if (await membershipRepository.GetGuardianAsync(request.ParticipantId, request.GuardianUserId, ct) is null)
            {
                membershipRepository.AddGuardian(new CampGuardian
                {
                    participant_id = request.ParticipantId,
                    guardian_user_id = request.GuardianUserId,
                    tenant_id = request.TenantId,
                    camp_id = request.CampId
                });
            }
        }, ct);
    #endregion

    #region Helpers
    // Eén transactie per event en één event tegelijk per kamp: alles lukt samen of niets
    private Task HandleOnceAsync(Guid eventId, string eventName, int tenantId, Guid campId, Func<Task> change, CancellationToken ct) =>
        messagingLock.RunAsync($"camp:{campId}", async () =>
        {
            if (await processedEventRepository.IsEventProcessedAsync(eventId, ct))
            {
                logger.LogInformation("Event {EventId} has already been processed.", eventId);
                return;
            }

            await change();

            processedEventRepository.AddProcessedEvent(new ProcessedEvent
            {
                event_id = eventId,
                event_name = eventName,
                processed_at = UtcNow()
            });

            // Eerst opslaan: de berekening hieronder leest het read model opnieuw uit de database
            await conversationRepository.SaveChangesAsync(ct);

            await SyncParticipantsAsync(tenantId, campId, ct);
            await conversationRepository.SaveChangesAsync(ct);
        }, ct);

    // Zet de deelnemers van elke groepschat gelijk met het read model
    private async Task SyncParticipantsAsync(int tenantId, Guid campId, CancellationToken ct)
    {
        var conversations = await conversationRepository.GetGroupConversationsByCampIdAsync(tenantId, campId, ct);
        if (conversations.Count == 0)
        {
            return;
        }

        var staff = await membershipRepository.GetActiveStaffByCampIdAsync(tenantId, campId, ct);
        var children = await membershipRepository.GetActiveParticipantsByCampIdAsync(tenantId, campId, ct);
        var guardians = await membershipRepository.GetGuardiansByCampIdAsync(tenantId, campId, ct);
        var now = UtcNow();

        foreach (var conversation in conversations)
        {
            var childrenInGroup = children
                .Where(c => c.group_id == conversation.group_id)
                .Select(c => c.participant_id)
                .ToHashSet();

            // HashSet: een ouder met twee kinderen in de groep telt één keer,
            // en blijft erin zolang er nog één kind in de groep zit
            var expected = staff
                .Where(s => s.group_id is null || s.group_id == conversation.group_id)
                .Select(s => s.staff_user_id)
                .Concat(guardians.Where(g => childrenInGroup.Contains(g.participant_id)).Select(g => g.guardian_user_id))
                .ToHashSet();

            foreach (var participant in conversation.Participants)
            {
                var belongsHere = expected.Remove(participant.user_id);

                if (belongsHere && participant.left_at is not null)
                {
                    // Terug van weggeweest: dezelfde rij heropenen (unieke index op gesprek + gebruiker)
                    participant.left_at = null;
                    participant.joined_at = now;
                }
                else if (!belongsHere && participant.left_at is null)
                {
                    participant.left_at = now;
                }
            }

            // Wie nu nog overblijft, zat nog nooit in dit gesprek
            foreach (var userId in expected)
            {
                conversationRepository.AddParticipant(new ConversationParticipant
                {
                    conversation_participant_id = Guid.NewGuid(),
                    conversation_id = conversation.conversation_id,
                    user_id = userId,
                    joined_at = now
                });
            }
        }
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
    #endregion
}
