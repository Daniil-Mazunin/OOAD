namespace Game;

public class StartCommand : ICommand
{
    private readonly IStartable _startable;

    public StartCommand(IStartable startable)
    {
        ArgumentNullException.ThrowIfNull(startable);
        _startable = startable;
    }

    public void Execute()
    {
        var gameObject = _startable.GameObject;
        var commandName = _startable.CommandName;

        foreach (var parameter in _startable.Parameters)
        {
            gameObject[parameter.Key] = parameter.Value;
        }

        var cmd = Ioc.Resolve<ICommand>($"Commands.{commandName}", gameObject);
        var injectable = (ICommand)Ioc.Resolve<ICommandInjectable>("Commands.CommandInjectable");
        var receiver = Ioc.Resolve<IMessageReceiver>("Game.CommandsReceiver");
        var send = Ioc.Resolve<ICommand>("Commands.Send", injectable, receiver);
        var repeatable = Ioc.Resolve<ICommand>($"Macro.{commandName}", cmd, send);

        ((ICommandInjectable)injectable).Inject(repeatable);
        gameObject[$"repeatable{commandName}"] = injectable;
        send.Execute();
    }
}
