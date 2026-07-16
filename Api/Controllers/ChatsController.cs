using Messenger.Api.Contracts;
using Messenger.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Messenger.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/chats")]
public class ChatsController(ChatService chatService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChatDto>>> GetMyChats(CancellationToken cancellationToken)
    {
        var chats = await chatService.GetMyChatsAsync(cancellationToken);
        return Ok(chats.Select(c => c.ToDto()).ToList());
    }

    [HttpPost("personal")]
    public async Task<ActionResult<ChatDto>> CreatePersonal(
        [FromBody] CreatePersonalChatRequest request,
        CancellationToken cancellationToken)
    {
        var chat = await chatService.CreatePersonalAsync(request.UserId, cancellationToken);
        return Ok(chat.ToDto());
    }

    [HttpPost("group")]
    public async Task<ActionResult<ChatDto>> CreateGroup(
        [FromBody] CreateGroupChatRequest request,
        CancellationToken cancellationToken)
    {
        var chat = await chatService.CreateGroupAsync(request.Name, cancellationToken);
        return Ok(chat.ToDto());
    }

    [HttpPost("{chatId:int}/participants")]
    public async Task<IActionResult> AddParticipant(
        int chatId,
        [FromBody] AddParticipantRequest request,
        CancellationToken cancellationToken)
    {
        await chatService.AddParticipantAsync(chatId, request.UserId, request.Role, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{chatId:int}/participants/{userId:int}")]
    public async Task<IActionResult> RemoveParticipant(
        int chatId,
        int userId,
        CancellationToken cancellationToken)
    {
        await chatService.RemoveParticipantAsync(chatId, userId, cancellationToken);
        return NoContent();
    }
}
