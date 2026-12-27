using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

public class GroupCreatedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<GroupCreated>
{
    public async Task Consume(ConsumeContext<GroupCreated> context)
    {
        // Initialize event ID
        Guid? eventId = context.MessageId;

        // Check if event ID is null
        if (eventId == null)
        {
            throw new InvalidOperationException($"The EventId of message {context.MessageId} is null.");
        }

        // Create request object for group conversation provisioning
        var request = new GroupConversationCreate
        (
            TenantId: context.Message.TenantId,
            CampId: context.Message.CampId,
            GroupId: context.Message.GroupId,
            Title: context.Message.Name
        );
        
        // Get cancellation token from context
        var ct = context.CancellationToken;

        await conversationProvisioningService.ProvisionGroupConversationAsync(eventId.Value, request, ct);
    }
}
