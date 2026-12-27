using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using Microsoft.AspNetCore.SignalR;

namespace KampConnect.Messaging.Service.Hubs;

/// <summary>Stuurt een nieuw bericht live naar alle toestellen van de deelnemers.</summary>
public class ChatNotifier(IHubContext<ChatHub, IChatClient> hubContext)
{
    /// <param name="sender">Wie het bericht stuurde.</param>
    /// <param name="result">Resultaat van SendMessageAsync, met bericht en ontvangers.</param>
    /// <param name="senderConnectionId">
    /// Verbinding die het bericht al als antwoord krijgt (hub). Leeg bij REST: dan krijgen alle toestellen het.
    /// </param>
    public async Task MessageSentAsync(MessagingUserContext sender, MessageResult result, string? senderConnectionId = null)
    {
        var message = result.Message!;

        var others = (result.RecipientUserIds ?? [])
            .Where(userId => userId != sender.UserId)
            .Select(userId => ChatGroups.ForUser(sender.TenantId, userId))
            .ToList();

        if (others.Count > 0)
        {
            await hubContext.Clients.Groups(others).MessageReceived(message);
        }

        // De andere toestellen van de afzender zelf
        string[] excluded = senderConnectionId is null ? [] : [senderConnectionId];
        await hubContext.Clients.GroupExcept(ChatGroups.ForUser(sender.TenantId, sender.UserId), excluded).MessageReceived(message);
    }
}
