namespace Game;

public class GameLoopCommand : ICommand
{
    private readonly ICommandQueue _queue;
    private readonly object _scope;
    private readonly IExceptionHandlerRegistry _exceptionHandlers;

    public GameLoopCommand(
        ICommandQueue queue,
        object scope,
        IExceptionHandlerRegistry exceptionHandlers)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(exceptionHandlers);

        _queue = queue;
        _scope = scope;
        _exceptionHandlers = exceptionHandlers;
    }

    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();

        while (_queue.TryDequeue(out var command))
        {
            try
            {
                command.Execute();
            }
            catch (Exception ex)
            {
                var handler = _exceptionHandlers.Resolve(command, ex);
                handler.Handle(command, ex);
            }
        }
    }
}
