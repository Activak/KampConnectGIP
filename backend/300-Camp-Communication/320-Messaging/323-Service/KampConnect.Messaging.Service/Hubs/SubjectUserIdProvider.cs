using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace KampConnect.Messaging.Service.Hubs;

public class SubjectUserIdProvider: IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        return connection.User?.FindFirst(KampConnectClaimTypes.Subject)?.Value;
    }
}
