namespace Game;

public class RethrowExceptionHandler : IExceptionHandler
{
    public void Handle(ICommand command, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(exception);

        exception.Data["Command"] = command;
        throw exception;
    }
}
