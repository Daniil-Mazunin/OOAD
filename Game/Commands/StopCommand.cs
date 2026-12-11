namespace Game;

public class StopCommand : ICommand
{
    private readonly IStopable _stopable;

    public StopCommand(IStopable stopable)
    {
        ArgumentNullException.ThrowIfNull(stopable);
        _stopable = stopable;
    }

    public void Execute()
    {
        var key = $"repeatable{_stopable.CommandName}";
        if (!_stopable.GameObject.TryGetValue(key, out var command) || command is not ICommandInjectable injectable)
        {
            throw new InvalidOperationException($"Repeatable command '{_stopable.CommandName}' is not active.");
        }

        injectable.Inject(new EmptyCommand());
    }
}
