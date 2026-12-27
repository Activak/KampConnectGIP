using KampConnect.Messaging.Business.Contracts.Requests;
namespace KampConnect.Messaging.Business.Contracts.Interfaces;

public interface IConversationProvisioningService
{
    public Task ProvisionGroupConversationAsync(Guid eventId, GroupConversationCreate request, CancellationToken ct = default);
}
