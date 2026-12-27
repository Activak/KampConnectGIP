namespace KampConnect.Messaging.Service.Hubs;

public static class ChatGroups
{
    public static string ForUser(int tenantId, Guid userId)
        => $"tenant:{tenantId}:user:{userId}";
}
