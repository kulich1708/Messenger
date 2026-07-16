using Messenger.Application.Abstractions;
using Messenger.Data;
using Messenger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Messenger.Infrastructure.Repositories;

public class ChatRepository(AppDbContext db) : IChatRepository
{
    public Task<Chat?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Chats.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Chat?> GetByIdWithParticipantsAsync(int id, CancellationToken cancellationToken = default) =>
        db.Chats
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Chat>> GetForUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Chats
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Where(c => c.Participants.Any(p => p.UserId == userId))
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Chat?> FindPersonalChatAsync(int userId1, int userId2, CancellationToken cancellationToken = default) =>
        db.Chats
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Where(c => c.Type == ChatType.Personal)
            .Where(c => c.Participants.Any(p => p.UserId == userId1)
                     && c.Participants.Any(p => p.UserId == userId2))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(Chat chat, CancellationToken cancellationToken = default) =>
        await db.Chats.AddAsync(chat, cancellationToken);
}
