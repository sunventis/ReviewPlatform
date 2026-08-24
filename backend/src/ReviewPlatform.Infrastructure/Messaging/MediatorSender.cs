using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Infrastructure.Messaging;

internal sealed class MediatorSender(IServiceProvider services) : ISender
{
    private static readonly MethodInfo SendCoreMethod = typeof(MediatorSender)
        .GetMethod(nameof(SendCoreAsync), BindingFlags.Instance | BindingFlags.NonPublic)!;

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        var method = SendCoreMethod.MakeGenericMethod(request.GetType(), typeof(TResponse));
        return (Task<TResponse>)method.Invoke(this, [request, cancellationToken])!;
    }

    private Task<TResponse> SendCoreAsync<TRequest, TResponse>(TRequest request,
        CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();
        RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(request, cancellationToken);
        foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
        {
            var next = pipeline;
            pipeline = () => behavior.Handle(request, next, cancellationToken);
        }

        return pipeline();
    }
}
