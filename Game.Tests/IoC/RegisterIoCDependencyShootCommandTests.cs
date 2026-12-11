using Moq;
using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyShootCommandTests : IDisposable
{
    public RegisterIoCDependencyShootCommandTests()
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
    public void Execute_RegistersShootCommand_ResolvesUsingAdapterAndReceiver()
    {
        var gameObject = new GameObject();
        var shootable = new Mock<IShootable>().Object;
        var receiver = new Mock<IMessageReceiver>().Object;

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IShootable", (object[] _) => shootable).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] _) => receiver).Execute();

        new RegisterIoCDependencyShootCommand().Execute();

        var command = Ioc.Resolve<ICommand>("Commands.Shoot", gameObject);

        Assert.NotNull(command);
        Assert.IsType<ShootCommand>(command);
    }
}
