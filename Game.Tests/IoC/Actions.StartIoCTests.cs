using Moq;
using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyActionsStartTests : IDisposable
{
    public RegisterIoCDependencyActionsStartTests()
    {
        new InitCommand().Execute();
        var testScope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", testScope).Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void Execute_RegistersActionsStart_ResolvesWithIStartable()
    {
        new RegisterIoCDependencyActionsStart().Execute();
        var mockStartable = new Mock<IStartable>();

        var actionStart = Ioc.Resolve<ICommand>("Actions.Start", mockStartable.Object);

        Assert.NotNull(actionStart);
        Assert.IsType<StartCommand>(actionStart);
    }

    [Fact]
    public void Execute_RegistersActionsStart_AdaptsOrderViaIoC()
    {
        new RegisterIoCDependencyActionsStart().Execute();
        var mockStartable = new Mock<IStartable>();
        var rawOrder = new GameObject();

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IStartable",
            (object[] args) => mockStartable.Object).Execute();

        var actionStart = Ioc.Resolve<ICommand>("Actions.Start", rawOrder);

        Assert.NotNull(actionStart);
        Assert.IsType<StartCommand>(actionStart);
    }
}
