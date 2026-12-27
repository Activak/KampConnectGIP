using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Messaging.Service.Consumers;

/// <summary>Leiding toegewezen: toevoegen aan de groepschat (of aan alle groepschats van het kamp).</summary>
public class StaffAssignedConsumer(IConversationProvisioningService conversationProvisioningService) : IConsumer<StaffAssigned>
{
    public Task Consume(ConsumeContext<StaffAssigned> context)
    {
        var message = context.Message;
        var eventId = context.MessageId ?? throw new InvalidOperationException("StaffAssigned has no MessageId.");

        return conversationProvisioningService.AssignStaffAsync(eventId, new StaffAssign(
            message.StaffAssignmentId, message.TenantId, message.CampId, message.GroupId, message.StaffUserId), context.CancellationToken);
    }
}
