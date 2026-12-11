using Moq;
using Xunit;

namespace Game.Tests;

public class StopCommandTests
{
    [Fact]
    public void Execute_ReplacesInjectedCommandWithEmptyCommand()
    {
        var injectable = new CommandInjectableCommand();
        var mockPreviousCommand = new Mock<ICommand>();
        mockPreviousCommand.Setup(c => c.Execute()).Throws(new InvalidOperationException("Should not be executed"));
        injectable.Inject(mockPreviousCommand.Object);

        var gameObject = new GameObject();
        gameObject["repeatableMove"] = injectable;

        var stopable = new Mock<IStopable>();
        stopable.SetupGet(s => s.GameObject).Returns(gameObject);
        stopable.SetupGet(s => s.CommandName).Returns("Move");

        var stopCommand = new StopCommand(stopable.Object);

        stopCommand.Execute();

        var exception = Record.Exception(() => injectable.Execute());
        Assert.Null(exception);
        mockPreviousCommand.Verify(c => c.Execute(), Times.Never);
    }

    [Fact]
    public void Execute_WhenRepeatableCommandMissingOrInvalid_ThrowsInvalidOperationException()
    {
        var gameObject = new GameObject();
        var stopable = new Mock<IStopable>();
        stopable.SetupGet(s => s.GameObject).Returns(gameObject);
        stopable.SetupGet(s => s.CommandName).Returns("Move");

        var stopCommand = new StopCommand(stopable.Object);

        Assert.Throws<InvalidOperationException>(() => stopCommand.Execute());

        gameObject["repeatableMove"] = new object();

        Assert.Throws<InvalidOperationException>(() => stopCommand.Execute());
    }

    [Fact]
    public void Constructor_ThrowsWhenStopableIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StopCommand(null!));
    }
}
