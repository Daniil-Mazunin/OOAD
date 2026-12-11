namespace Game;

public class RegisterIoCDependencyGameLoop : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Loop",
            (object[] args) =>
            {
                var queue = (ICommandQueue)args[0];
                var scope = args[1];
                var registry = Ioc.Resolve<IExceptionHandlerRegistry>("Exceptions.Registry");
                return new GameLoopCommand(queue, scope, registry);
            }
        ).Execute();
    }
}
