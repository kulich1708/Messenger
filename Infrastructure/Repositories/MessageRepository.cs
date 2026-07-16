using Messenger.Application.Abstractions;
using Messenger.Data;
using Messenger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Messenger.Infrastructure.Repositories;

public class MessageRepository(AppDbContext db) : IMessageRepository
{
    public Task<Message?> GetByIdWithDeliveriesAsync(int id, CancellationToken cancellationToken = default) =>
        db.Messages
            .Include(m => m.Deliveries)
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Message?> GetByAuthorAndClientMessageIdAsync(
        int authorUserId,
        Guid clientMessageId,
        CancellationToken cancellationToken = default) =>
        db.Messages
            .Include(m => m.Deliveries)
            .Include(m => m.User)
            .FirstOrDefaultAsync(
                m => m.UserId == authorUserId && m.ClientMessageId == clientMessageId,
                cancellationToken);

    public async Task<IReadOnlyList<Message>> GetHistoryAsync(
        int chatId,
        int? beforeMessageId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = db.Messages
            .AsNoTracking()
            .Include(m => m.Deliveries)
            .Include(m => m.User)
            .Where(m => m.ChatId == chatId);

        if (beforeMessageId is int beforeId)
        {
            var before = await db.Messages
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == beforeId && m.ChatId == chatId, cancellationToken);

            if (before is null)
                return [];

            query = query.Where(m =>
                m.CreatedAt < before.CreatedAt
                || (m.CreatedAt == before.CreatedAt && m.Id < before.Id));
        }

        var messages = await query
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        messages.Reverse();
        return messages;
    }

    public async Task<IReadOnlyList<Message>> SearchAsync(
        int chatId,
        string query,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"%{query.Trim()}%";

        return await db.Messages
            .AsNoTracking()
            .Include(m => m.Deliveries)
            .Include(m => m.User)
            .Where(m => m.ChatId == chatId)
            .Where(m => EF.Functions.ILike(m.Text, pattern))
            .OrderByDescending(m => m.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
