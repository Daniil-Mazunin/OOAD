using System.Collections.Concurrent;

namespace Game;

public class ExceptionHandlerRegistry : IExceptionHandlerRegistry
{
    private readonly ConcurrentDictionary<(Type CommandType, Type ExceptionType), IExceptionHandler> _handlers = new();
    private readonly IExceptionHandler _defaultHandler;

    public ExceptionHandlerRegistry() : this(new RethrowExceptionHandler())
    {
    }

    public ExceptionHandlerRegistry(IExceptionHandler defaultHandler)
    {
        ArgumentNullException.ThrowIfNull(defaultHandler);
        _defaultHandler = defaultHandler;
    }

    public void Register(Type commandType, Type exceptionType, IExceptionHandler handler)
    {
        ArgumentNullException.ThrowIfNull(commandType);
        ArgumentNullException.ThrowIfNull(exceptionType);
        ArgumentNullException.ThrowIfNull(handler);

        _handlers[(commandType, exceptionType)] = handler;
    }

    public IExceptionHandler Resolve(ICommand command, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(exception);

        if (_handlers.TryGetValue((command.GetType(), exception.GetType()), out var handler))
        {
            return handler;
        }

        return _defaultHandler;
    }
}
