using ReviewPlatform.Application.Abstractions.Persistence;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Infrastructure.Messaging;

internal sealed class TransactionBehavior<TRequest, TResponse>(ITransactionExecutor transactionExecutor)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken) => request is ITransactionalCommand
        ? transactionExecutor.ExecuteAsync(_ => next(), cancellationToken)
        : next();
}
