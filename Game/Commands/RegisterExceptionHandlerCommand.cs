namespace Game;

public class RegisterExceptionHandlerCommand : ICommand
{
    private readonly IExceptionHandlerRegistry _registry;
    private readonly Type _commandType;
    private readonly Type _exceptionType;
    private readonly IExceptionHandler _handler;

    public RegisterExceptionHandlerCommand(
        IExceptionHandlerRegistry registry,
        Type commandType,
        Type exceptionType,
        IExceptionHandler handler)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(commandType);
        ArgumentNullException.ThrowIfNull(exceptionType);
        ArgumentNullException.ThrowIfNull(handler);

        _registry = registry;
        _commandType = commandType;
        _exceptionType = exceptionType;
        _handler = handler;
    }

    public void Execute()
    {
        _registry.Register(_commandType, _exceptionType, _handler);
    }
}
