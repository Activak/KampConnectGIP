using KampConnect.Messaging.Business.Contracts.Interfaces;
using Microsoft.Extensions.Logging;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Data.Interface.Repository;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Messaging;

namespace KampConnect.Messaging.Business.Logic.Implementation;

public class ConversationProvisioningService(IProcessedEventRepository processedEventRepository,
                                             IConversationRepository conversationRepository,
                                             TimeProvider timeProvider,
                                             ILogger<ConversationProvisioningService> logger): IConversationProvisioningService
{
    public async Task ProvisionGroupConversationAsync(Guid eventId, GroupConversationCreate request, CancellationToken ct = default)
    {
        if (await processedEventRepository.IsEventProcessedAsync(eventId, ct))
        {
            logger.LogInformation("Event {EventId} has already been processed.", eventId);
            return;
        }
        
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var conversation = new Conversation
        {
            conversation_id = Guid.NewGuid(),
            tenant_id = request.TenantId,
            conversation_type = ConversationType.group,
            conversation_audience = ConversationAudience.group_guardians,
            camp_id = request.CampId,
            group_id = request.GroupId,
            title = request.Title,
            created_at = now
        };

        var processedEvent = new ProcessedEvent
        {
            event_id = eventId,
            event_name = "camp.GroupCreated.v1",
            processed_at = now
        };

        conversationRepository.AddConversation(conversation);
        processedEventRepository.AddProcessedEvent(processedEvent);

        await conversationRepository.SaveChangesAsync(ct);
    }
}
