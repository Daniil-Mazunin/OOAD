namespace Game;

public class ShootCommand : ICommand
{
    private readonly IShootable _shootable;
    private readonly IMessageReceiver _receiver;

    public ShootCommand(IShootable shootable, IMessageReceiver receiver)
    {
        ArgumentNullException.ThrowIfNull(shootable);
        ArgumentNullException.ThrowIfNull(receiver);

        _shootable = shootable;
        _receiver = receiver;
    }

    public void Execute()
    {
        var fireCommand = Ioc.Resolve<ICommand>("Game.Projectile.Spawn", _shootable);
        var sendCommand = Ioc.Resolve<ICommand>("Commands.Send", fireCommand, _receiver);
        sendCommand.Execute();
    }
}
