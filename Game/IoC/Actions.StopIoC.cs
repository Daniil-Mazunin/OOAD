namespace Game;

public class RegisterIoCDependencyActionsStop : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Actions.Stop",
            (object[] args) =>
            {
                if (args[0] is IStopable stopable)
                {
                    return new StopCommand(stopable);
                }

                var adapted = Ioc.Resolve<IStopable>("Adapters.IStopable", args[0]);
                return new StopCommand(adapted);
            }
        ).Execute();
    }
}
