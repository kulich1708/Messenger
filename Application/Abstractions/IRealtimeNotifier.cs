using Messenger.Domain;

namespace Messenger.Application.Abstractions;

public interface IRealtimeNotifier
{
    Task NotifyMessageAsync(Message message, IReadOnlyCollection<int> recipientUserIds, CancellationToken cancellationToken = default);

    Task NotifyStatusAsync(
        int chatId,
        int messageId,
        int recipientUserId,
        DeliveryStatus status,
        int authorUserId,
        CancellationToken cancellationToken = default);
}
