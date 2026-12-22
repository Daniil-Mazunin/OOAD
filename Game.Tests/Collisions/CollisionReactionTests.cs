using Moq;

namespace Game.Tests.Collisions;

public class CollisionReactionTests
{
    [Fact]
    public void RegisteredRolesArePreservedInBothArgumentOrders()
    {
        var source = new GameObject();
        var target = new GameObject();
        var fallback = new Mock<Action<IUObject, IUObject>>();
        var registered = new Mock<Action<IUObject, IUObject>>();
        var reactions = new CollisionReactionTable(fallback.Object);
        reactions.RegisterReaction("Zeta", "Alpha", registered.Object);

        reactions.React("Zeta", "Alpha", source, target);
        reactions.React("Alpha", "Zeta", target, source);

        registered.Verify(react => react(source, target), Times.Exactly(2));
        registered.VerifyNoOtherCalls();
        fallback.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Disk", 1, 0)]
    [InlineData("Other", 0, 1)]
    public void IdenticalAndUnregisteredPairsPreserveArgumentOrder(
        string secondShape, int expectedRegisteredCalls, int expectedDefaultCalls)
    {
        var first = new GameObject();
        var second = new GameObject();
        var fallback = new Mock<Action<IUObject, IUObject>>();
        var registered = new Mock<Action<IUObject, IUObject>>();
        var reactions = new CollisionReactionTable(fallback.Object);
        reactions.RegisterReaction("Disk", "Disk", registered.Object);

        reactions.React("Disk", secondShape, first, second);

        registered.Verify(react => react(first, second), Times.Exactly(expectedRegisteredCalls));
        fallback.Verify(react => react(first, second), Times.Exactly(expectedDefaultCalls));
        registered.VerifyNoOtherCalls();
        fallback.VerifyNoOtherCalls();
    }

    [Fact]
    public void ConstructorRejectsMissingDefaultReaction()
    {
        Action<IUObject, IUObject>? defaultReaction = null;

        var error = Record.Exception(() => new CollisionReactionTable(defaultReaction!));

        Assert.Equal("defaultReaction", Assert.IsType<ArgumentNullException>(error).ParamName);
    }
}
