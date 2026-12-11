using Xunit;

namespace Game.Tests;

public class SetPropertyCommandTests
{
    [Fact]
    public void Execute_SetsPropertyOnGameObject()
    {
        var gameObject = new GameObject();
        var cmd = new SetPropertyCommand(gameObject, "Fuel", 100);

        cmd.Execute();

        Assert.Equal(100, gameObject["Fuel"]);
    }

    [Fact]
    public void Constructor_InvalidArguments_ThrowsExceptions()
    {
        var gameObject = new GameObject();

        Assert.Throws<ArgumentNullException>(() => new SetPropertyCommand(null!, "Key", 1));
        Assert.Throws<ArgumentNullException>(() => new SetPropertyCommand(gameObject, null!, 1));
        Assert.Throws<ArgumentException>(() => new SetPropertyCommand(gameObject, " ", 1));
        Assert.Throws<ArgumentNullException>(() => new SetPropertyCommand(gameObject, "Key", null!));
    }
}
