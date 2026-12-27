using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Ouder goedgekeurd: toevoegen aan de chat van de groep van het kind.</summary>
public class GuardianApprovedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<GuardianApproved>
{
    public Task Consume(ConsumeContext<GuardianApproved> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("GuardianApproved has no MessageId.");

        return conversationProvisioningService.ApproveGuardianAsync(eventId, new GuardianApprove(
            message.ParticipantId, message.TenantId, message.CampId, message.GuardianUserId), context.CancellationToken);
    }
}
