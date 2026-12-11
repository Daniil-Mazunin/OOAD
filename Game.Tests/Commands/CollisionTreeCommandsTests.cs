using Moq;
using Xunit;

namespace Game.Tests;

public class CollisionTreeCommandsTests
{
    private static ICollidable CreateBoundable(Aabb bounds)
    {
        var mock = new Mock<ICollidable>();
        mock.SetupGet(c => c.Bounds).Returns(bounds);
        return mock.Object;
    }

    [Fact]
    public void UpdateCollisionTreeCommand_UpdatesSpatialIndexWithObjectBounds()
    {
        var spatialIndexMock = new Mock<ISpatialIndex>();
        var obj = new Mock<IUObject>().Object;
        var expectedBounds = Aabb.FromCenterAndRadius(new Vector(new[] { 10, 20 }), 5);
        var collidable = CreateBoundable(expectedBounds);

        new UpdateCollisionTreeCommand(obj, collidable, spatialIndexMock.Object).Execute();

        spatialIndexMock.Verify(i => i.UpdateObjectBounds(obj, expectedBounds), Times.Once);
    }

    [Fact]
    public void CheckCollisionsCommand_SkipsSelfAndChecksReturnedCandidates()
    {
        var spatialIndexMock = new Mock<ISpatialIndex>();
        var first = new Mock<IUObject>().Object;
        var near = new Mock<IUObject>().Object;
        var expectedBounds = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5);
        var collidable = CreateBoundable(expectedBounds);

        spatialIndexMock.Setup(i => i.ContainsObject(first)).Returns(true);
        spatialIndexMock.Setup(i => i.ContainsObject(near)).Returns(true);
        spatialIndexMock.Setup(i => i.FindIntersectingObjects(expectedBounds)).Returns(new[] { first, near });

        var checkedPairs = new List<(IUObject, IUObject)>();
        new CheckCollisionsCommand(
            first,
            collidable,
            spatialIndexMock.Object,
            (a, b) => new ActionCommand(() => checkedPairs.Add((a, b)))).Execute();

        Assert.Single(checkedPairs);
        Assert.Same(first, checkedPairs[0].Item1);
        Assert.Same(near, checkedPairs[0].Item2);
    }

    [Fact]
    public void CheckCollisionsCommand_WhenObjectNotInTree_DoesNotQueryIndex()
    {
        var spatialIndexMock = new Mock<ISpatialIndex>();
        var obj = new Mock<IUObject>().Object;
        var collidable = CreateBoundable(Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5));

        spatialIndexMock.Setup(i => i.ContainsObject(obj)).Returns(false);

        new CheckCollisionsCommand(
            obj,
            collidable,
            spatialIndexMock.Object,
            (_, _) => new EmptyCommand()).Execute();

        spatialIndexMock.Verify(i => i.FindIntersectingObjects(It.IsAny<Aabb>()), Times.Never);
    }

    [Fact]
    public void CheckCollisionsCommand_StopsWhenObjectLeavesTreeDuringReaction()
    {
        var tree = new AabbTree();
        var ship = new Mock<IUObject>().Object;
        var firstHit = new Mock<IUObject>().Object;
        var secondHit = new Mock<IUObject>().Object;
        var bounds = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 10);

        tree.UpdateObjectBounds(ship, bounds);
        tree.UpdateObjectBounds(firstHit, bounds);
        tree.UpdateObjectBounds(secondHit, bounds);

        var checkedPairs = new List<(IUObject, IUObject)>();
        new CheckCollisionsCommand(
            ship,
            CreateBoundable(bounds),
            tree,
            (a, b) => new ActionCommand(() =>
            {
                checkedPairs.Add((a, b));
                tree.RemoveObject(ship);
            })).Execute();

        Assert.Single(checkedPairs);
    }

    [Fact]
    public void CheckAllCollisionsCommand_DeduplicatesSymmetricPairs()
    {
        var tree = new AabbTree();
        var first = new Mock<IUObject>().Object;
        var second = new Mock<IUObject>().Object;
        var bounds = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 10);
        var collidable = CreateBoundable(bounds);

        tree.UpdateObjectBounds(first, bounds);
        tree.UpdateObjectBounds(second, bounds);

        var checkedPairs = new List<(IUObject, IUObject)>();
        new CheckAllCollisionsCommand(
            new[] { first, second },
            _ => collidable,
            tree,
            (a, b) => new ActionCommand(() => checkedPairs.Add((a, b)))).Execute();

        Assert.Single(checkedPairs);
        Assert.Same(first, checkedPairs[0].Item1);
        Assert.Same(second, checkedPairs[0].Item2);
    }

    [Fact]
    public void LeaveCollisionTreeCommand_RemovesObjectFromSpatialIndex()
    {
        var spatialIndexMock = new Mock<ISpatialIndex>();
        var obj = new Mock<IUObject>().Object;

        new LeaveCollisionTreeCommand(obj, spatialIndexMock.Object).Execute();

        spatialIndexMock.Verify(i => i.RemoveObject(obj), Times.Once);
    }

    [Fact]
    public void Constructors_NullArguments_ThrowArgumentNullException()
    {
        var spatialIndex = new Mock<ISpatialIndex>().Object;
        var obj = new Mock<IUObject>().Object;
        var collidable = CreateBoundable(Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 1));

        Assert.Throws<ArgumentNullException>(() => new UpdateCollisionTreeCommand(null!, collidable, spatialIndex));
        Assert.Throws<ArgumentNullException>(() => new UpdateCollisionTreeCommand(obj, null!, spatialIndex));
        Assert.Throws<ArgumentNullException>(() => new UpdateCollisionTreeCommand(obj, collidable, null!));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionsCommand(null!, collidable, spatialIndex, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionsCommand(obj, null!, spatialIndex, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionsCommand(obj, collidable, null!, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionsCommand(obj, collidable, spatialIndex, null!));
        Assert.Throws<ArgumentNullException>(() => new CheckAllCollisionsCommand(null!, _ => collidable, spatialIndex, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckAllCollisionsCommand(new[] { obj }, null!, spatialIndex, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckAllCollisionsCommand(new[] { obj }, _ => collidable, null!, (_, _) => new EmptyCommand()));
        Assert.Throws<ArgumentNullException>(() => new CheckAllCollisionsCommand(new[] { obj }, _ => collidable, spatialIndex, null!));
        Assert.Throws<ArgumentNullException>(() => new LeaveCollisionTreeCommand(null!, spatialIndex));
        Assert.Throws<ArgumentNullException>(() => new LeaveCollisionTreeCommand(obj, null!));
    }
}
