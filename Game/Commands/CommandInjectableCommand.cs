public class CommandInjectableCommand : ICommand, ICommandInjectable
{
    private ICommand? _injectedCommand;

    public void Inject(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _injectedCommand = command;
    }

    public void Execute()
    {
        if (_injectedCommand is null)
        {
            throw new InvalidOperationException("Command not injected");
        }

        _injectedCommand.Execute();
    }
}
