using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyPropertyCommandsTests : IDisposable
{
    public RegisterIoCDependencyPropertyCommandsTests()
    {
        new InitCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", scope).Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void Execute_RegistersGetAndSetPropertyDependencies()
    {
        new RegisterIoCDependencyPropertyCommands().Execute();
        var gameObject = new GameObject();

        var setCommand = Ioc.Resolve<ICommand>("Object.SetProperty", gameObject, "Speed", 15);
        Assert.IsType<SetPropertyCommand>(setCommand);
        setCommand.Execute();

        var value = Ioc.Resolve<int>("Object.GetProperty", gameObject, "Speed");
        Assert.Equal(15, value);
    }
}
