namespace Game;

public class RegisterIoCDependencyShootCommand : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Shoot",
            (object[] args) =>
            {
                var obj = args[0];
                var adapter = (IShootable)Ioc.Resolve<object>("Adapters.IShootable", obj);
                var receiver = Ioc.Resolve<IMessageReceiver>("Game.CommandsReceiver");
                return new ShootCommand(adapter, receiver);
            }
        ).Execute();
    }
}
