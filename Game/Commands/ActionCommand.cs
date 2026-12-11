namespace Game;

public class ActionCommand : ICommand
{
    private readonly Action _action;

    public ActionCommand(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _action = action;
    }

    public void Execute()
    {
        _action();
    }
}
