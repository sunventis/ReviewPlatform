namespace ReviewPlatform.Application.Abstractions.Persistence;

public interface ITransactionExecutor
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken);
}
