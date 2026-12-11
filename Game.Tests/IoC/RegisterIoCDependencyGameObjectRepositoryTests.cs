using Xunit;

namespace Game.Tests.IoC;

public class RegisterIoCDependencyGameObjectRepositoryTests : IDisposable
{
    public RegisterIoCDependencyGameObjectRepositoryTests()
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
    public void Execute_RegistersRepository_AndResolvesSameSingletonInstance()
    {
        new RegisterIoCDependencyGameObjectRepository().Execute();

        var repo1 = Ioc.Resolve<IGameObjectRepository>("Repository.GameObject");
        var repo2 = Ioc.Resolve<IGameObjectRepository>("Repository.GameObject");

        Assert.NotNull(repo1);
        Assert.IsType<GameObjectRepository>(repo1);
        Assert.Same(repo1, repo2);
    }
}
