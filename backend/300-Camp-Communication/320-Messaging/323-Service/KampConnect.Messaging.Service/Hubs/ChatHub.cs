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
    private MessagingUserContext GetUserContext()
    {
        if (!Guid.TryParse(Context.User?.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var userId))
        {
            throw new HubException("Unauthorized");
        }

        if (!int.TryParse(Context.User?.FindFirst(KampConnectClaimTypes.TenantId)?.Value, out var tenantId))
        {
            throw new HubException("Unauthorized");
        }

        return new MessagingUserContext(tenantId, userId);
    }

    public override async Task OnConnectedAsync()
    {
        var userContext = GetUserContext();
        var chatGroup = ChatGroups.ForUser(userContext.TenantId, userContext.UserId);

        await Groups.AddToGroupAsync(Context.ConnectionId, chatGroup);

        await base.OnConnectedAsync();
    }

    public async Task<MessageDto> SendMessage(Guid conversationId, string body)
    {
        var userContext = GetUserContext();

        var result = await messageService.SendMessageAsync( userContext,
                                                            conversationId,
                                                            new MessageCreate(body),
                                                            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException($"Failed to send message: {result.Error}");
        }

        var ids = result.RecipientUserIds?.Where(userId => userId != userContext.UserId)
                                          .Select(userId => ChatGroups.ForUser(userContext.TenantId, userId))
                                          .ToList();

        if (ids is not null && ids.Any())
        {
            await Clients.Groups(ids).MessageReceived(result.Message!);
        }

        await Clients.OthersInGroup(ChatGroups.ForUser(userContext.TenantId, userContext.UserId)).MessageReceived(result.Message!);

        return result.Message!;
    }
}

