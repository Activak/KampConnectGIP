
using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Logic.Implementation;

namespace Microsoft.Extensions.DependencyInjection;

public static class MessagingBusinessEx
{
    public static IServiceCollection AddMessagingBusiness(this IServiceCollection services)
    {
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IConversationProvisioningService, ConversationProvisioningService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
