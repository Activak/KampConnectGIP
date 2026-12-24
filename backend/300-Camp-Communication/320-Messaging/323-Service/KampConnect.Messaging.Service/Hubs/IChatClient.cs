namespace KampConnect.Messaging.Service.Hubs;

public interface IChatClient
{
    Task Pong(string message);
}
