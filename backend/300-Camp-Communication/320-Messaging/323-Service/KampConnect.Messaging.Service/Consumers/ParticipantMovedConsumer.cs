using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Kind verplaatst: de ouders schuiven mee naar de chat van de nieuwe groep.</summary>
public class ParticipantMovedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<ParticipantMoved>
{
    public Task Consume(ConsumeContext<ParticipantMoved> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("ParticipantMoved has no MessageId.");

        return conversationProvisioningService.MoveParticipantAsync(eventId, new ParticipantMove(
            message.ParticipantId, message.TenantId, message.CampId, message.ToGroupId, message.ChildUserId,
            context.SentTime?.ToUniversalTime() ?? DateTime.UtcNow), context.CancellationToken);
    }
}
