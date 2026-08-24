using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Abstractions.Persistence;

namespace ReviewPlatform.Infrastructure.Persistence;

internal sealed class EfTransactionExecutor(ApplicationDbContext dbContext) : ITransactionExecutor
{
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var result = await operation(cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
