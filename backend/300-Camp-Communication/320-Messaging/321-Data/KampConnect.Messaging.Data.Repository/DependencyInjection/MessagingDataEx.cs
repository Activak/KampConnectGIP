using KampConnect.Messaging.Data.Interface.Repository;
using KampConnect.Messaging.Data.Repository.Implementation;

namespace Microsoft.Extensions.DependencyInjection;

public static class MessagingDataEx
{
    public static IServiceCollection AddMessagingData(this IServiceCollection services)
    {
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IProcessedEventRepository, ProcessedEventRepository>();
        services.AddScoped<ICampMembershipRepository, CampMembershipRepository>();
        services.AddScoped<IMessagingLock, MessagingLock>();
        
        return services;
    }
}
