using Moq;
using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyActionsStopTests : IDisposable
{
    public RegisterIoCDependencyActionsStopTests()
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
    public void Execute_RegistersActionsStop_ResolvesWithIStopableAndStops()
    {
        new RegisterIoCDependencyActionsStop().Execute();
        var gameObject = new GameObject();
        var injectable = new CommandInjectableCommand();
        gameObject["repeatableMove"] = injectable;

        var stopable = new Mock<IStopable>();
        stopable.SetupGet(s => s.GameObject).Returns(gameObject);
        stopable.SetupGet(s => s.CommandName).Returns("Move");

        var actionStop = Ioc.Resolve<ICommand>("Actions.Stop", stopable.Object);

        Assert.NotNull(actionStop);
        Assert.IsType<StopCommand>(actionStop);
        actionStop.Execute();

        var exception = Record.Exception(() => injectable.Execute());
        Assert.Null(exception);
    }

    [Fact]
    public void Execute_RegistersActionsStop_AdaptsOrderViaIoC()
    {
        new RegisterIoCDependencyActionsStop().Execute();
        var mockStopable = new Mock<IStopable>();
        var rawOrder = new GameObject();

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IStopable",
            (object[] args) => mockStopable.Object).Execute();

        var actionStop = Ioc.Resolve<ICommand>("Actions.Stop", rawOrder);

        Assert.NotNull(actionStop);
        Assert.IsType<StopCommand>(actionStop);
    }
}
