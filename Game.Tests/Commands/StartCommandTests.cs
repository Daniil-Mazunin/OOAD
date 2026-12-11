using Moq;
using Xunit;

namespace Game.Tests;

public class StartCommandTests : IDisposable
{
    public StartCommandTests()
    {
        new InitCommand().Execute();
        var testScope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", testScope).Execute();
        new RegisterDependencyCommandInjectableCommand().Execute();
        new RegisterIoCDependencySendCommand().Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    private static Mock<IStartable> CreateStartableMock(
        IUObject gameObject,
        string commandName,
        IReadOnlyDictionary<string, object>? parameters = null)
    {
        var startable = new Mock<IStartable>();
        startable.SetupGet(s => s.GameObject).Returns(gameObject);
        startable.SetupGet(s => s.CommandName).Returns(commandName);
        startable.SetupGet(s => s.Parameters).Returns(parameters ?? new Dictionary<string, object>());
        return startable;
    }

    [Fact]
    public void Constructor_NullStartable_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new StartCommand(null!));
    }

    [Fact]
    public void Execute_StartsCommand_SetsParametersUsesInjectableAndSendsToReceiver()
    {
        var gameObject = new GameObject();
        var velocity = new Vector(new[] { 1, 2 });
        var startable = CreateStartableMock(
            gameObject,
            "Move",
            new Dictionary<string, object> { ["Speed"] = velocity });

        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();

        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(true);
        mockReceiver.Setup(r => r.Receive(It.IsAny<ICommand>()))
            .Callback<ICommand>(c => c.Execute());

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Move", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Move", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        var startCommand = new StartCommand(startable.Object);

        startCommand.Execute();

        Assert.Same(velocity, gameObject["Speed"]);
        mockReceiver.Verify(r => r.CanAccept(It.IsAny<ICommand>()), Times.Once);
        mockReceiver.Verify(r => r.Receive(It.IsAny<ICommand>()), Times.Once);
        mockRepeatableCommand.Verify(c => c.Execute(), Times.Once);
        var stored = gameObject["repeatableMove"];
        Assert.IsAssignableFrom<ICommandInjectable>(stored);
    }

    [Fact]
    public void Execute_ThrowsException_WhenReceiverCannotAcceptCommand()
    {
        var gameObject = new GameObject();
        var startable = CreateStartableMock(gameObject, "Attack");
        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();

        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(false);

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Attack", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Attack", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        var startCommand = new StartCommand(startable.Object);

        Assert.Throws<InvalidOperationException>(() => startCommand.Execute());
    }

    [Fact]
    public void Execute_ThrowsException_WhenReceiverThrowsOnReceive()
    {
        var gameObject = new GameObject();
        var startable = CreateStartableMock(gameObject, "Shoot");
        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();

        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(true);
        mockReceiver.Setup(r => r.Receive(It.IsAny<ICommand>()))
            .Throws(new InvalidOperationException("Receiver error"));

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Shoot", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Shoot", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        var startCommand = new StartCommand(startable.Object);

        Assert.Throws<InvalidOperationException>(() => startCommand.Execute());
    }

    [Fact]
    public void Execute_ThrowsException_WhenCommandExecutionFails()
    {
        var gameObject = new GameObject();
        var startable = CreateStartableMock(gameObject, "Rotate");
        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();

        mockRepeatableCommand.Setup(c => c.Execute()).Throws(new ArgumentException("Command error"));
        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(true);
        mockReceiver.Setup(r => r.Receive(It.IsAny<ICommand>()))
            .Callback<ICommand>(c => c.Execute());

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Rotate", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Rotate", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        var startCommand = new StartCommand(startable.Object);

        Assert.Throws<ArgumentException>(() => startCommand.Execute());
    }

    [Fact]
    public void Execute_StoredInjectableIsExecutable()
    {
        var gameObject = new GameObject();
        var startable = CreateStartableMock(gameObject, "Heal");
        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();

        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(true);
        mockReceiver.Setup(r => r.Receive(It.IsAny<ICommand>()))
            .Callback<ICommand>(c => c.Execute());

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Heal", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Heal", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        var startCommand = new StartCommand(startable.Object);
        startCommand.Execute();

        var stored = (ICommand)gameObject["repeatableHeal"];
        var newCommand = new Mock<ICommand>();
        ((ICommandInjectable)stored).Inject(newCommand.Object);
        stored.Execute();

        newCommand.Verify(c => c.Execute(), Times.Once);
    }

    [Fact]
    public void Execute_SendsInjectableToReceiver_SoStopCommandCancelsBeforeFirstRun()
    {
        var gameObject = new GameObject();
        var startable = CreateStartableMock(gameObject, "Move");
        var stopable = new Mock<IStopable>();
        stopable.SetupGet(s => s.GameObject).Returns(gameObject);
        stopable.SetupGet(s => s.CommandName).Returns("Move");

        var mockBaseCommand = new Mock<ICommand>();
        var mockRepeatableCommand = new Mock<ICommand>();
        var mockReceiver = new Mock<IMessageReceiver>();
        ICommand? queuedCommand = null;

        mockReceiver.Setup(r => r.CanAccept(It.IsAny<ICommand>())).Returns(true);
        mockReceiver.Setup(r => r.Receive(It.IsAny<ICommand>()))
            .Callback<ICommand>(c => queuedCommand = c);

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Move", (object[] args) => mockBaseCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.Move", (object[] args) => mockRepeatableCommand.Object).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] args) => mockReceiver.Object).Execute();

        new StartCommand(startable.Object).Execute();
        new StopCommand(stopable.Object).Execute();
        queuedCommand!.Execute();

        mockRepeatableCommand.Verify(c => c.Execute(), Times.Never);
    }
}
