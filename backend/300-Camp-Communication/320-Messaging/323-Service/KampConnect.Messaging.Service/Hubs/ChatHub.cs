using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace KampConnect.Messaging.Service.Hubs;

[Authorize(Policy = AuthorizationConstants.RequiresTenantPolicy)]
public class ChatHub(IMessageService messageService): Hub<IChatClient>
{
    public async Task<MessageDto> SendMessage(Guid conversationId, string body)
    {
        if (!Guid.TryParse(Context.User?.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var userId))
        {
            throw new HubException("Unauthorized");
        }

        if (!int.TryParse(Context.User?.FindFirst(KampConnectClaimTypes.TenantId)?.Value, out var tenantId))
        {
            throw new HubException("Unauthorized");
        }

        var result = await messageService.SendMessageAsync(new MessagingUserContext(tenantId, userId),
                                                            conversationId,
                                                            new MessageCreate(body),
                                                            CancellationToken.None);

        if (!result.Succeeded)
        {
            throw new HubException($"Failed to send message: {result.Error}");
        }

        var ids = result.RecipientUserIds?.Select(id => id.ToString()).ToList();

        if (ids is not null && ids.Any())
        {
            await Clients.Users(ids).MessageReceived(result.Message!);
        }

        return result.Message!;
    }

}

