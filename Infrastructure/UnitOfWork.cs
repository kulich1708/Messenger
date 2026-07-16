using Messenger.Data;
using Messenger.Application.Abstractions;

namespace Messenger.Infrastructure;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
