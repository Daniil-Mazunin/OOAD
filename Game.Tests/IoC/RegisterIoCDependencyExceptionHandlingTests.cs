using Moq;
using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyExceptionHandlingTests : IDisposable
{
    public RegisterIoCDependencyExceptionHandlingTests()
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
    public void Execute_RegistersRegistryHandlerRegistrationAndHandleCommand()
    {
        new RegisterIoCDependencyExceptionHandling().Execute();

        var registry = Ioc.Resolve<IExceptionHandlerRegistry>("Exceptions.Registry");
        Assert.NotNull(registry);

        var handled = false;
        var handlerMock = new Mock<IExceptionHandler>();
        handlerMock.Setup(h => h.Handle(It.IsAny<ICommand>(), It.IsAny<Exception>()))
            .Callback(() => handled = true);

        Ioc.Resolve<ICommand>(
            "Exceptions.Handler.Register",
            typeof(EmptyCommand),
            typeof(InvalidOperationException),
            handlerMock.Object).Execute();

        var handleCmd = Ioc.Resolve<ICommand>(
            "Exceptions.Handle",
            new EmptyCommand(),
            new InvalidOperationException("test"));

        handleCmd.Execute();

        Assert.True(handled);
    }
}
