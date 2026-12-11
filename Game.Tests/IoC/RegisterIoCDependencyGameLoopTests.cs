using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyGameLoopTests : IDisposable
{
    private readonly object _scope;

    public RegisterIoCDependencyGameLoopTests()
    {
        new InitCommand().Execute();
        _scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();
        new RegisterIoCDependencyExceptionHandling().Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void Execute_RegistersGameLoop_ResolvesAndRunsQueue()
    {
        new RegisterIoCDependencyGameLoop().Execute();
        var queue = new CommandQueue();
        var ran = false;
        queue.Enqueue(new ActionCommand(() => ran = true));

        var loop = Ioc.Resolve<ICommand>("Game.Loop", queue, _scope);

        Assert.IsType<GameLoopCommand>(loop);
        loop.Execute();
        Assert.True(ran);
    }
}
