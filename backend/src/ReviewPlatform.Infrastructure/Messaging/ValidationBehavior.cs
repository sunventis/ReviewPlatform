using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Infrastructure.Messaging;

internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IRequestValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var errors = validators.SelectMany(x => x.Validate(request))
            .GroupBy(x => x.Key)
            .ToDictionary(x => x.Key, x => x.SelectMany(v => v.Value).Distinct().ToArray());
        if (errors.Count == 0) return next();

        if (typeof(TResponse).IsGenericType &&
            typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var error = new Error("validation.failed", "Lütfen hatalı alanları kontrol edin.",
                ErrorType.Validation, errors);
            return Task.FromResult((TResponse)Activator.CreateInstance(typeof(TResponse), [null, error])!);
        }

        throw new InvalidOperationException(
            $"Validated request {typeof(TRequest).Name} must return Result<T>.");
    }
}
