using Messenger.Domain;

namespace Messenger.Application.Abstractions;

public interface IChatRepository
{
    Task<Chat?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Chat?> GetByIdWithParticipantsAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Chat>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<Chat?> FindPersonalChatAsync(int userId1, int userId2, CancellationToken cancellationToken = default);
    Task AddAsync(Chat chat, CancellationToken cancellationToken = default);
}
