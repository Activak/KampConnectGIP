using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace KampConnect.Messaging.Service.Hubs;

[Authorize(Policy = AuthorizationConstants.RequiresTenantPolicy)]
public class ChatHub: Hub<IChatClient>
{
    public Task Ping(string message)
    {
        return Clients.Caller.Pong(message);
    }
}
