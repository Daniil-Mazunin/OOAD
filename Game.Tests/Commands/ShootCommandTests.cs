using Moq;
using Xunit;

namespace Game.Tests;

public class ShootCommandTests : IDisposable
{
    public ShootCommandTests()
    {
        new InitCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", scope).Execute();
        new RegisterIoCDependencySendCommand().Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void Execute_SpawnsProjectileAndSendsToReceiver()
    {
        var shootable = new Mock<IShootable>();
        shootable.SetupGet(s => s.ProjectileType).Returns("Torpedo");
        shootable.SetupGet(s => s.Position).Returns(new Vector(new[] { 10, 20 }));
        shootable.SetupGet(s => s.ProjectileVelocity).Returns(new Vector(new[] { 3, 4 }));

        var fireCommand = new Mock<ICommand>();
        var receiver = new Mock<IMessageReceiver>();
        receiver.Setup(r => r.CanAccept(fireCommand.Object)).Returns(true);

        Ioc.Resolve<ICommand>("IoC.Register", "Game.Projectile.Spawn",
            (object[] args) =>
            {
                Assert.Same(shootable.Object, args[0]);
                return fireCommand.Object;
            }).Execute();

        new ShootCommand(shootable.Object, receiver.Object).Execute();

        receiver.Verify(r => r.Receive(fireCommand.Object), Times.Once);
    }

    [Fact]
    public void Constructor_NullArguments_ThrowsArgumentNullException()
    {
        var shootable = new Mock<IShootable>().Object;
        var receiver = new Mock<IMessageReceiver>().Object;

        Assert.Throws<ArgumentNullException>(() => new ShootCommand(null!, receiver));
        Assert.Throws<ArgumentNullException>(() => new ShootCommand(shootable, null!));
    }
}
