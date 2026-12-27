using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Leiding ingetrokken: geen toegang meer tot de groepschat.</summary>
public class StaffRevokedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<StaffRevoked>
{
    public Task Consume(ConsumeContext<StaffRevoked> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("StaffRevoked has no MessageId.");

        return conversationProvisioningService.RevokeStaffAsync(eventId, new StaffRevoke(
            message.StaffAssignmentId, message.TenantId, message.CampId, message.GroupId, message.StaffUserId), context.CancellationToken);
    }
}
