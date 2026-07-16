using System.Security.Claims;
using Messenger.Application.Services;
using Messenger.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Messenger.Infrastructure.Realtime;

[Authorize]
public class ChatHub(MessageService messageService, ChatService chatService) : Hub
{
    public async Task JoinChat(int chatId)
    {
        try
        {
            await chatService.EnsureCanAccessAsync(chatId);
            await Groups.AddToGroupAsync(Context.ConnectionId, ChatGroup(chatId));
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public Task LeaveChat(int chatId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatGroup(chatId));

    public async Task AckDelivered(int messageId)
    {
        try
        {
            await messageService.MarkDeliveredAsync(messageId);
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task AckRead(int[] messageIds)
    {
        try
        {
            await messageService.MarkReadAsync(messageIds);
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        await base.OnConnectedAsync();
    }

    private int GetUserId()
    {
        var value = Context.User?.FindFirstValue("sub")
            ?? Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("nameid");

        if (value is null || !int.TryParse(value, out var userId))
            throw new HubException("Пользователь не авторизован.");

        return userId;
    }

    public static string ChatGroup(int chatId) => $"chat:{chatId}";
    public static string UserGroup(int userId) => $"user:{userId}";
}
