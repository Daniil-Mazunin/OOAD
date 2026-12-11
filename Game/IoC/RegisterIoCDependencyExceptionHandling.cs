namespace Game;

public class RegisterIoCDependencyExceptionHandling : ICommand
{
    public void Execute()
    {
        var registry = new ExceptionHandlerRegistry();

        Ioc.Resolve<ICommand>("IoC.Register", "Exceptions.Registry",
            (object[] args) => registry
        ).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Exceptions.Handler.Register",
            (object[] args) =>
            {
                var commandType = (Type)args[0];
                var exceptionType = (Type)args[1];
                var handler = (IExceptionHandler)args[2];
                return new RegisterExceptionHandlerCommand(registry, commandType, exceptionType, handler);
            }
        ).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Exceptions.Handle",
            (object[] args) =>
            {
                var command = (ICommand)args[0];
                var exception = (Exception)args[1];
                var handler = registry.Resolve(command, exception);
                return new ActionCommand(() => handler.Handle(command, exception));
            }
        ).Execute();
    }
}
