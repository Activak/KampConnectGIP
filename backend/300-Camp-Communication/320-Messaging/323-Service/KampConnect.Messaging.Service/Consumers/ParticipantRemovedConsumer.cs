using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Kind uit het kamp: de ouders verlaten de chat, tenzij er nog een ander kind in de groep zit.</summary>
public class ParticipantRemovedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<ParticipantRemoved>
{
    public Task Consume(ConsumeContext<ParticipantRemoved> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("ParticipantRemoved has no MessageId.");

        return conversationProvisioningService.RemoveParticipantAsync(eventId, new ParticipantRemove(
            message.ParticipantId, message.TenantId, message.CampId, message.GroupId, message.ChildUserId), context.CancellationToken);
    }
}
