using Messenger.Application.Abstractions;
using Messenger.Data;
using Messenger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Messenger.Infrastructure.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Login == login, cancellationToken);

    public Task<bool> ExistsByLoginAsync(string login, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Login == login, cancellationToken);

    public Task<bool> ExistsByLoginAsync(string login, int excludeUserId, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Login == login && u.Id != excludeUserId, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await db.Users.AddAsync(user, cancellationToken);
}
