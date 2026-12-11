using Xunit;

namespace Game.Tests;

public class ActionCommandTests
{
    [Fact]
    public void Execute_InvokesAction()
    {
        var invoked = false;
        var command = new ActionCommand(() => invoked = true);

        command.Execute();

        Assert.True(invoked);
    }

    [Fact]
    public void Constructor_NullAction_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ActionCommand(null!));
    }
}
