namespace Game;

public class RegisterIoCDependencyPropertyCommands : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Object.GetProperty",
            (object[] args) =>
            {
                var gameObject = (IUObject)args[0];
                var key = (string)args[1];
                return gameObject[key];
            }
        ).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Object.SetProperty",
            (object[] args) =>
            {
                var gameObject = (IUObject)args[0];
                var key = (string)args[1];
                var value = args[2];
                return new SetPropertyCommand(gameObject, key, value);
            }
        ).Execute();
    }
}
