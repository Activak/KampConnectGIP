using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Messaging.Service.Controllers;

// Gedeeld door alle Messaging-controllers: gebruiker uit het token halen en fouten naar HTTP vertalen
public abstract class MessagingControllerBase : ControllerBase
{
    #region Helpers
    protected async Task<IActionResult> Execute<TResult>(Func<MessagingUserContext, Task<TResult>> action, Func<TResult, IActionResult> onSuccess)
        where TResult : IMessagingResult
    {
        if (!Guid.TryParse(User.FindFirst(KampConnectClaimTypes.Subject)?.Value, out var userId))
        {
            return Unauthorized();
        }

        // Token zonder (geldige) tenant krijgt geen toegang tot organisatiegegevens
        if (!int.TryParse(User.FindFirst(KampConnectClaimTypes.TenantId)?.Value, out var tenantId))
        {
            return Forbid();
        }

        var result = await action(new MessagingUserContext(tenantId, userId));
        return result.Succeeded ? onSuccess(result) : ToError(result);
    }

    // Fouten volgens RFC 7807 (Problem Details), zoals in de OpenAPI
    private IActionResult ToError(IMessagingResult result) => result.Error switch
    {
        MessagingError.ValidationFailed => ValidationProblem(new ValidationProblemDetails(result.ValidationErrors ?? new Dictionary<string, string[]>())),
        MessagingError.ConversationNotFound or MessagingError.MessageNotFound => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status404NotFound),
        MessagingError.NotInSameCamp => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status403Forbidden),
        _ => Problem(title: result.Error.ToString(), statusCode: StatusCodes.Status409Conflict)
    };
    #endregion
}
