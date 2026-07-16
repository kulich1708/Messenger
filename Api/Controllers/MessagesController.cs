using Messenger.Api.Contracts;
using Messenger.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Messenger.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/chats/{chatId:int}/messages")]
public class MessagesController(MessageService messageService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetHistory(
        int chatId,
        [FromQuery] int? beforeMessageId,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var messages = await messageService.GetHistoryAsync(chatId, beforeMessageId, limit, cancellationToken);
        return Ok(messages.Select(m => m.ToDto()).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<MessageDto>> Send(
        int chatId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var message = await messageService.SendAsync(
            chatId,
            request.Text,
            request.ClientMessageId,
            cancellationToken);

        return Ok(message.ToDto());
    }

    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> Search(
        int chatId,
        [FromQuery] string q,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var messages = await messageService.SearchAsync(chatId, q, limit, cancellationToken);
        return Ok(messages.Select(m => m.ToDto()).ToList());
    }

    [HttpPost("{messageId:int}/delivered")]
    public async Task<IActionResult> MarkDelivered(
        int chatId,
        int messageId,
        CancellationToken cancellationToken)
    {
        await messageService.MarkDeliveredAsync(messageId, cancellationToken);
        return NoContent();
    }

    [HttpPost("read")]
    public async Task<IActionResult> MarkRead(
        int chatId,
        [FromBody] MarkReadRequest request,
        CancellationToken cancellationToken)
    {
        await messageService.MarkReadAsync(request.MessageIds, cancellationToken);
        return NoContent();
    }
}
