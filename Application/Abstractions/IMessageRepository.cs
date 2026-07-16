using Messenger.Domain;

namespace Messenger.Application.Abstractions;

public interface IMessageRepository
{
    Task<Message?> GetByIdWithDeliveriesAsync(int id, CancellationToken cancellationToken = default);

    Task<Message?> GetByAuthorAndClientMessageIdAsync(
        int authorUserId,
        Guid clientMessageId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Message>> GetHistoryAsync(
        int chatId,
        int? beforeMessageId,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Message>> SearchAsync(
        int chatId,
        string query,
        int limit,
        CancellationToken cancellationToken = default);
}
