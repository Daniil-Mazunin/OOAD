namespace Game;

public class RegisterIoCDependencyActionsStart : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Actions.Start",
            (object[] args) =>
            {
                if (args[0] is IStartable startable)
                {
                    return new StartCommand(startable);
                }

                var adapted = Ioc.Resolve<IStartable>("Adapters.IStartable", args[0]);
                return new StartCommand(adapted);
            }
        ).Execute();
    }
}
