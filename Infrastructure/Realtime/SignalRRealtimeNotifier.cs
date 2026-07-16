using Messenger.Api.Realtime;
using Messenger.Application.Abstractions;
using Messenger.Domain;
using Microsoft.AspNetCore.SignalR;

namespace Messenger.Infrastructure.Realtime;

public class SignalRRealtimeNotifier(IHubContext<ChatHub> hub) : IRealtimeNotifier
{
    public Task NotifyMessageAsync(
        Message message,
        IReadOnlyCollection<int> recipientUserIds,
        CancellationToken cancellationToken = default)
    {
        var dto = new RealtimeMessageDto(
            message.Id,
            message.ChatId,
            message.UserId,
            message.User?.Login ?? $"user-{message.UserId}",
            message.ClientMessageId,
            message.Text,
            message.CreatedAt);

        var users = recipientUserIds.Select(id => id.ToString()).ToList();
        return hub.Clients.Users(users).SendAsync("messageReceived", dto, cancellationToken);
    }

    public Task NotifyStatusAsync(
        int chatId,
        int messageId,
        int recipientUserId,
        DeliveryStatus status,
        int authorUserId,
        CancellationToken cancellationToken = default)
    {
        var dto = new RealtimeStatusDto(chatId, messageId, recipientUserId, status.ToString());
        return hub.Clients.User(authorUserId.ToString())
            .SendAsync("messageStatusChanged", dto, cancellationToken);
    }
}
