using KampConnect.Messaging.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Messaging.Service.Hubs;

public interface IChatClient
{
    public Task MessageReceived(MessageDto message);
}
