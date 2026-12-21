using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Contracts.Interfaces;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;

namespace KampConnect.Identity.Service.Consumers;

/// <summary>
/// De leiding keurde een kampaanvraag goed: de ouder wordt lid (guardian) van de organisatie,
/// zodat hij daarna kan inloggen met die tenant. Idempotent: een tweede keer verandert niets.
/// </summary>
public class GuardianApprovedConsumer(
    ITenantMembershipService tenantMembershipService,
    ILogger<GuardianApprovedConsumer> logger) : IConsumer<GuardianApproved>
{
    public async Task Consume(ConsumeContext<GuardianApproved> context)
    {
        var message = context.Message;

        var result = await tenantMembershipService.AddGuardianAsync(message.TenantId, message.GuardianUserId, context.CancellationToken);

        // Gebruiker bestaat niet (meer): opnieuw proberen helpt niet, dus loggen en doorgaan
        if (result.Error == MembershipError.UserUnavailable)
        {
            logger.LogWarning("Guardian {UserId} for join request {JoinRequestId} not found; no role added",
                message.GuardianUserId, message.JoinRequestId);
            return;
        }

        // Andere fouten (bv. rol ontbreekt): exception, zodat MassTransit opnieuw probeert
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to add guardian {message.GuardianUserId} to tenant {message.TenantId}: {result.Error}");
        }
    }
}
