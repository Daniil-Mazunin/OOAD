using Moq;
using Xunit;

namespace Game.Tests;

public class CheckCollisionCommandTests
{
    private static ICircleCollidable CreateCollidable(int x, int y, int radius)
    {
        var mock = new Mock<ICircleCollidable>();
        var position = new Vector(new[] { x, y });
        mock.SetupGet(c => c.Position).Returns(position);
        mock.SetupGet(c => c.Radius).Returns(radius);
        mock.SetupGet(c => c.Bounds).Returns(() => Aabb.FromCenterAndRadius(position, Math.Max(0, radius)));
        return mock.Object;
    }

    [Fact]
    public void Execute_WhenColliding_ExecutesCollisionCommandLazily()
    {
        var first = CreateCollidable(0, 0, 5);
        var second = CreateCollidable(8, 0, 4);
        var reaction = new Mock<ICommand>();

        var command = new CheckCollisionCommand(
            first,
            second,
            CheckCollisionCommand.CirclesIntersect,
            () => reaction.Object);

        command.Execute();

        reaction.Verify(c => c.Execute(), Times.Once);
    }

    [Fact]
    public void Execute_WhenTouchingBoundary_TriggersCollision()
    {
        var first = CreateCollidable(0, 0, 5);
        var second = CreateCollidable(10, 0, 5);
        var reaction = new Mock<ICommand>();

        var command = new CheckCollisionCommand(
            first,
            second,
            CheckCollisionCommand.CirclesIntersect,
            () => reaction.Object);

        command.Execute();

        reaction.Verify(c => c.Execute(), Times.Once);
    }

    [Fact]
    public void Execute_WhenNotColliding_DoesNotCreateOrExecuteCollisionCommand()
    {
        var first = CreateCollidable(0, 0, 5);
        var second = CreateCollidable(11, 0, 5);
        var factoryCalls = 0;

        var command = new CheckCollisionCommand(
            first,
            second,
            CheckCollisionCommand.CirclesIntersect,
            () =>
            {
                factoryCalls++;
                return new EmptyCommand();
            });

        command.Execute();

        Assert.Equal(0, factoryCalls);
    }

    [Fact]
    public void Execute_GenericCollidable_SupportsNonCircularShapes()
    {
        var first = new Mock<ICollidable>();
        var second = new Mock<ICollidable>();
        first.SetupGet(c => c.Bounds).Returns(new Aabb(new Vector(new[] { 0, 0 }), new Vector(new[] { 10, 2 })));
        second.SetupGet(c => c.Bounds).Returns(new Aabb(new Vector(new[] { 9, 1 }), new Vector(new[] { 20, 4 })));

        var reaction = new Mock<ICommand>();
        var command = new CheckCollisionCommand<ICollidable>(
            first.Object,
            second.Object,
            (a, b) => a.Bounds.Intersects(b.Bounds),
            () => reaction.Object);

        command.Execute();

        reaction.Verify(c => c.Execute(), Times.Once);
    }

    [Fact]
    public void CirclesIntersect_LargeCoordinatesAndRadii_DoesNotOverflow()
    {
        var first = CreateCollidable(-1_500_000_000, 0, 5);
        var second = CreateCollidable(1_500_000_000, 0, 5);
        Assert.False(CheckCollisionCommand.CirclesIntersect(first, second));

        var hugeA = CreateCollidable(-1_600_000_000, 0, 1_600_000_000);
        var hugeB = CreateCollidable(1_600_000_001, 0, 1_600_000_000);
        Assert.False(CheckCollisionCommand.CirclesIntersect(hugeA, hugeB));

        var touchingA = CreateCollidable(-1_600_000_000, 0, 1_600_000_000);
        var touchingB = CreateCollidable(1_600_000_000, 0, 1_600_000_000);
        Assert.True(CheckCollisionCommand.CirclesIntersect(touchingA, touchingB));
    }

    [Fact]
    public void CirclesIntersect_NegativeRadius_ThrowsArgumentOutOfRangeException()
    {
        var first = CreateCollidable(0, 0, -1);
        var second = CreateCollidable(0, 0, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CheckCollisionCommand.CirclesIntersect(first, second));
    }

    [Fact]
    public void Constructor_NullArguments_ThrowsArgumentNullException()
    {
        var collidable = CreateCollidable(0, 0, 1);

        Assert.Throws<ArgumentNullException>(() =>
            new CheckCollisionCommand(null!, collidable, (_, _) => false, () => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() =>
            new CheckCollisionCommand(collidable, null!, (_, _) => false, () => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() =>
            new CheckCollisionCommand(collidable, collidable, null!, () => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() =>
            new CheckCollisionCommand(collidable, collidable, (_, _) => false, null!));
    }
}
