using KampConnect.Messaging.Business.Contracts.Interfaces;
using KampConnect.Messaging.Business.Contracts.Requests;
using KampConnect.Messaging.Service.Hubs;
using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampConnect.Messaging.Service.Controllers;

[ApiController]
[Route("api/conversations")]
[Authorize(Policy = AuthorizationConstants.RequiresTenantPolicy)]
public class ConversationsController(
    IConversationService conversationService,
    IMessageService messageService,
    ChatNotifier chatNotifier) : MessagingControllerBase
{
    #region Conversations
    [HttpGet]
    public Task<IActionResult> GetConversations([FromQuery] Guid? campId, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default) =>
        Execute(user => conversationService.GetConversationsAsync(user, campId, page, pageSize, ct), r => Ok(r.Page));

    [HttpGet("{conversationId:guid}")]
    public Task<IActionResult> GetConversation(Guid conversationId, CancellationToken ct = default) =>
        Execute(user => conversationService.GetConversationAsync(user, conversationId, ct), r => Ok(r.Conversation));

    // 201 bij een nieuw gesprek, 200 als het al bestond
    [HttpPost]
    public Task<IActionResult> StartDirectConversation(DirectConversationCreate request, CancellationToken ct = default) =>
        Execute(user => conversationService.StartDirectConversationAsync(user, request, ct),
            r => r.Created ? Created($"/api/conversations/{r.Conversation!.ConversationId}", r.Conversation) : Ok(r.Conversation));

    [HttpPut("{conversationId:guid}/mute")]
    public Task<IActionResult> Mute(Guid conversationId, ConversationMute request, CancellationToken ct = default) =>
        Execute(user => conversationService.MuteAsync(user, conversationId, request, ct), _ => NoContent());

    [HttpPost("{conversationId:guid}/read")]
    public Task<IActionResult> MarkRead(Guid conversationId, ConversationRead request, CancellationToken ct = default) =>
        Execute(user => conversationService.MarkReadAsync(user, conversationId, request, ct), _ => NoContent());
    #endregion

    #region Messages
    [HttpGet("{conversationId:guid}/messages")]
    public Task<IActionResult> GetMessages(Guid conversationId, [FromQuery] Guid? before, [FromQuery] int limit = 50, CancellationToken ct = default) =>
        Execute(user => messageService.GetMessagesAsync(user, conversationId, before, limit, ct), r => Ok(r.Messages));

    [HttpPost("{conversationId:guid}/messages")]
    public Task<IActionResult> SendMessage(Guid conversationId, MessageCreate request, CancellationToken ct = default) =>
        Execute(async user =>
        {
            var result = await messageService.SendMessageAsync(user, conversationId, request, ct);

            // Ook via REST krijgen de anderen het bericht live binnen
            if (result.Succeeded)
            {
                await chatNotifier.MessageSentAsync(user, result);
            }

            return result;
        }, r => StatusCode(StatusCodes.Status201Created, r.Message));
    #endregion
}
