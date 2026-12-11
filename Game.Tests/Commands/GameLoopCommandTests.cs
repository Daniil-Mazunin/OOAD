using Moq;
using Xunit;

namespace Game.Tests;

public class GameLoopCommandTests : IDisposable
{
    private readonly object _scope;

    public GameLoopCommandTests()
    {
        new InitCommand().Execute();
        _scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void Execute_RunsAllQueuedCommandsAndHandlesExceptionsViaRegistry()
    {
        var queue = new CommandQueue();
        var registry = new ExceptionHandlerRegistry();
        var executed = new List<string>();
        var handled = false;

        var failingCmd = new Mock<ICommand>();
        failingCmd.Setup(c => c.Execute()).Throws(new InvalidOperationException("Failed"));

        var handler = new Mock<IExceptionHandler>();
        handler.Setup(h => h.Handle(failingCmd.Object, It.IsAny<InvalidOperationException>()))
            .Callback(() => handled = true);

        registry.Register(failingCmd.Object.GetType(), typeof(InvalidOperationException), handler.Object);

        queue.Enqueue(new ActionCommand(() => executed.Add("first")));
        queue.Enqueue(failingCmd.Object);
        queue.Enqueue(new ActionCommand(() => executed.Add("third")));

        var loop = new GameLoopCommand(queue, _scope, registry);
        loop.Execute();

        Assert.Equal(new[] { "first", "third" }, executed);
        Assert.True(handled);
    }

    [Fact]
    public void Constructor_NullArguments_ThrowsArgumentNullException()
    {
        var queue = new CommandQueue();
        var registry = new ExceptionHandlerRegistry();

        Assert.Throws<ArgumentNullException>(() => new GameLoopCommand(null!, _scope, registry));
        Assert.Throws<ArgumentNullException>(() => new GameLoopCommand(queue, null!, registry));
        Assert.Throws<ArgumentNullException>(() => new GameLoopCommand(queue, _scope, null!));
    }
}
