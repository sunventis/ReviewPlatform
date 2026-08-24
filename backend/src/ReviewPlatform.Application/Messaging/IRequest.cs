namespace ReviewPlatform.Application.Messaging;

public interface IRequest<out TResponse>;

public interface ICommand<out TResponse> : IRequest<TResponse>;

public interface IQuery<out TResponse> : IRequest<TResponse>;

public interface ITransactionalCommand;
