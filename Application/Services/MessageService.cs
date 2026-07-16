using Messenger.Application.Abstractions;
using Messenger.Domain;

namespace Messenger.Application.Services;

public class MessageService(
    IChatRepository chats,
    IUserRepository users,
    IMessageRepository messages,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IRealtimeNotifier realtime)
{
    public async Task<Message> SendAsync(
        int chatId,
        string text,
        Guid clientMessageId,
        CancellationToken cancellationToken = default)
    {
        var me = await users.GetByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");

        var existing = await messages.GetByAuthorAndClientMessageIdAsync(me.Id, clientMessageId, cancellationToken);
        if (existing is not null)
            return existing;

        var chat = await chats.GetByIdWithParticipantsAsync(chatId, cancellationToken)
            ?? throw new DomainException("Чат не найден.");

        var message = chat.SendMessage(me, text, clientMessageId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var recipients = message.Deliveries.Select(d => d.UserId).ToList();
        await realtime.NotifyMessageAsync(message, recipients, cancellationToken);

        return message;
    }

    public async Task MarkDeliveredAsync(int messageId, CancellationToken cancellationToken = default)
    {
        var message = await messages.GetByIdWithDeliveriesAsync(messageId, cancellationToken)
            ?? throw new DomainException("Сообщение не найдено.");

        var delivery = message.FindDelivery(currentUser.UserId)
            ?? throw new DomainException("Нет статуса доставки для этого пользователя.");

        if (!delivery.MarkDelivered())
            return;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await realtime.NotifyStatusAsync(
            message.ChatId,
            message.Id,
            currentUser.UserId,
            DeliveryStatus.Delivered,
            message.UserId,
            cancellationToken);
    }

    public async Task MarkReadAsync(IReadOnlyCollection<int> messageIds, CancellationToken cancellationToken = default)
    {
        if (messageIds.Count == 0)
            return;

        foreach (var messageId in messageIds.Distinct())
        {
            var message = await messages.GetByIdWithDeliveriesAsync(messageId, cancellationToken);
            if (message is null)
                continue;

            var delivery = message.FindDelivery(currentUser.UserId);
            if (delivery is null)
                continue;

            if (!delivery.MarkRead())
                continue;

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await realtime.NotifyStatusAsync(
                message.ChatId,
                message.Id,
                currentUser.UserId,
                DeliveryStatus.Read,
                message.UserId,
                cancellationToken);
        }
    }

    public async Task<IReadOnlyList<Message>> GetHistoryAsync(
        int chatId,
        int? beforeMessageId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        await EnsureCanReadAsync(chatId, cancellationToken);

        limit = Math.Clamp(limit, 1, 100);
        return await messages.GetHistoryAsync(chatId, beforeMessageId, limit, cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> SearchAsync(
        int chatId,
        string query,
        int limit,
        CancellationToken cancellationToken = default)
    {
        await EnsureCanReadAsync(chatId, cancellationToken);

        if (string.IsNullOrWhiteSpace(query))
            throw new DomainException("Поисковый запрос пустой.");

        limit = Math.Clamp(limit, 1, 100);
        return await messages.SearchAsync(chatId, query, limit, cancellationToken);
    }

    private async Task EnsureCanReadAsync(int chatId, CancellationToken cancellationToken)
    {
        var chat = await chats.GetByIdWithParticipantsAsync(chatId, cancellationToken)
            ?? throw new DomainException("Чат не найден.");

        if (chat.FindParticipant(currentUser.UserId) is null)
            throw new DomainException("Нет доступа к чату.");
    }
}
