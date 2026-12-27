using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Kind ingeschreven: de ouders horen in de chat van die groep.</summary>
public class ParticipantAddedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<ParticipantAdded>
{
    public Task Consume(ConsumeContext<ParticipantAdded> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("ParticipantAdded has no MessageId.");

        return conversationProvisioningService.AddParticipantAsync(eventId, new ParticipantAdd(
            message.ParticipantId, message.TenantId, message.CampId, message.GroupId, message.ChildUserId), context.CancellationToken);
    }
}
