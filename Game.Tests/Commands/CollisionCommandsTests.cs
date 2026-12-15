using Moq;
using Xunit;

namespace Game.Tests;

public class CollisionCommandsTests
{
    private static ICollidable CreateCollidable(int x, int y, int vx, int vy, string shape = "Ship", int angle = 0)
    {
        var mock = new Mock<ICollidable>();
        mock.SetupGet(c => c.Position).Returns(new Vector(new[] { x, y }));
        mock.SetupGet(c => c.Speed).Returns(new Vector(new[] { vx, vy }));
        mock.SetupGet(c => c.Shape).Returns(shape);
        mock.SetupGet(c => c.Angle).Returns(new Angle(angle));
        return mock.Object;
    }

    [Fact]
    public void CheckCollisionCommand_InvalidConstructorArgs_ThrowArgumentNullException()
    {
        var obj = new Mock<IUObject>().Object;
        var grid = new Mock<INeighborhoodGrid>().Object;
        var classifier = new Mock<ICollisionClassifier>().Object;
        var frame = new CollisionFrame();
        Func<IUObject, ICollidable> adapterFactory = _ => new Mock<ICollidable>().Object;
        Func<IUObject, IUObject, ICommand> collisionFactory = (_, _) => new Mock<ICommand>().Object;

        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(null!, grid, classifier, adapterFactory, collisionFactory, frame));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(obj, null!, classifier, adapterFactory, collisionFactory, frame));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(obj, grid, null!, adapterFactory, collisionFactory, frame));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(obj, grid, classifier, null!, collisionFactory, frame));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(obj, grid, classifier, adapterFactory, null!, frame));
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionCommand(obj, grid, classifier, adapterFactory, collisionFactory, null!));
    }

    [Fact]
    public void CheckCollisionCommand_InactiveGameObject_SkipsCheck()
    {
        var ship = new GameObject();
        var grid = new Mock<INeighborhoodGrid>();
        var classifier = new Mock<ICollisionClassifier>();

        var command = new CheckCollisionCommand(
            ship,
            grid.Object,
            classifier.Object,
            _ => CreateCollidable(0, 0, 0, 0),
            (_, _) => new EmptyCommand(),
            new CollisionFrame(),
            _ => true)
        {
        };

        var inactiveCommand = new CheckCollisionCommand(
            ship,
            grid.Object,
            classifier.Object,
            _ => CreateCollidable(0, 0, 0, 0),
            (_, _) => new EmptyCommand(),
            new CollisionFrame(),
            _ => false);

        inactiveCommand.Execute();

        grid.Verify(g => g.GetCandidates(It.IsAny<IUObject>()), Times.Never);
    }

    [Fact]
    public void CheckCollisionCommand_ExecutesCollisionHandlerOnlyForCollidingCandidates()
    {
        var ship = new GameObject();
        var torpedo = new GameObject();
        var asteroid = new GameObject();

        var shipCollidable = CreateCollidable(0, 0, 1, 0);
        var torpedoCollidable = CreateCollidable(1, 0, -1, 0, "Torpedo");
        var asteroidCollidable = CreateCollidable(10, 10, 0, 0, "Asteroid");

        var grid = new Mock<INeighborhoodGrid>();
        grid.Setup(g => g.GetCandidates(ship)).Returns(new IUObject[] { ship, torpedo, asteroid });

        var classifier = new Mock<ICollisionClassifier>();
        classifier.Setup(c => c.HasCollision(
                It.Is<ICollidable>(x => x.Shape == "Ship"),
                It.Is<ICollidable>(x => x.Shape == "Torpedo")))
            .Returns(true);
        classifier.Setup(c => c.HasCollision(
                It.Is<ICollidable>(x => x.Shape == "Ship"),
                It.Is<ICollidable>(x => x.Shape == "Asteroid")))
            .Returns(false);

        var collisionCommand = new Mock<ICommand>();
        var command = new CheckCollisionCommand(
            ship,
            grid.Object,
            classifier.Object,
            o =>
            {
                if (ReferenceEquals(o, ship)) return shipCollidable;
                if (ReferenceEquals(o, torpedo)) return torpedoCollidable;
                return asteroidCollidable;
            },
            (first, second) =>
            {
                Assert.Same(ship, first);
                Assert.Same(torpedo, second);
                return collisionCommand.Object;
            },
            new CollisionFrame());

        command.Execute();

        classifier.Verify(c => c.HasCollision(
            It.Is<ICollidable>(x => x.Shape == "Ship"),
            It.Is<ICollidable>(x => x.Shape == "Ship")), Times.Never);
        collisionCommand.Verify(c => c.Execute(), Times.Once);
    }

    [Fact]
    public void CheckCollisionCommand_OrdersHitsByEarliestContactAndStopsWhenInactive()
    {
        var torpedo = new GameObject();
        var farShip = new GameObject();
        var nearShip = new GameObject();

        var destroyed = new HashSet<IUObject>(ReferenceEqualityComparer.Instance);
        var hitOrder = new List<IUObject>();

        var torpedoCollidable = CreateCollidable(0, 0, 6, 0, "Torpedo");
        var farCollidable = CreateCollidable(5, 0, 0, 0, "Far");
        var nearCollidable = CreateCollidable(2, 0, 0, 0, "Near");

        var grid = new Mock<INeighborhoodGrid>();
        grid.Setup(g => g.GetCandidates(torpedo)).Returns(new IUObject[] { farShip, nearShip });

        var classifier = new Mock<ICollisionClassifier>();
        classifier.Setup(c => c.HasCollision(It.IsAny<ICollidable>(), It.IsAny<ICollidable>())).Returns(true);

        var command = new CheckCollisionCommand(
            torpedo,
            grid.Object,
            classifier.Object,
            o =>
            {
                if (ReferenceEquals(o, torpedo)) return torpedoCollidable;
                if (ReferenceEquals(o, farShip)) return farCollidable;
                return nearCollidable;
            },
            (_, target) => new ActionCommand(() =>
            {
                hitOrder.Add(target);
                destroyed.Add(torpedo);
            }),
            new CollisionFrame(),
            o => !destroyed.Contains(o));

        command.Execute();

        Assert.Single(hitOrder);
        Assert.Same(nearShip, hitOrder[0]);
    }

    [Fact]
    public void CheckCollisionCommand_OrdersMultipleHitsByTimeAndDistanceAndSkipsReportedPair()
    {
        var ship = new GameObject();
        var targetFar = new GameObject();
        var targetNear = new GameObject();

        var hitOrder = new List<IUObject>();
        var frame = new CollisionFrame();

        var shipCollidable = CreateCollidable(0, 0, 0, 0, "Ship");
        var farCollidable = CreateCollidable(2, 0, 0, 0, "Far");
        var nearCollidable = CreateCollidable(1, 0, 0, 0, "Near");

        var grid = new Mock<INeighborhoodGrid>();
        grid.Setup(g => g.GetCandidates(ship)).Returns(new IUObject[] { targetFar, targetNear });
        grid.Setup(g => g.GetCandidates(targetNear)).Returns(new IUObject[] { ship });

        var classifier = new Mock<ICollisionClassifier>();
        classifier.Setup(c => c.HasCollision(It.IsAny<ICollidable>(), It.IsAny<ICollidable>())).Returns(true);

        Func<IUObject, ICollidable> adapterFactory = o =>
        {
            if (ReferenceEquals(o, ship)) return shipCollidable;
            if (ReferenceEquals(o, targetFar)) return farCollidable;
            return nearCollidable;
        };

        var checkShip = new CheckCollisionCommand(
            ship,
            grid.Object,
            classifier.Object,
            adapterFactory,
            (_, target) => new ActionCommand(() => hitOrder.Add(target)),
            frame);

        checkShip.Execute();

        Assert.Equal(new IUObject[] { targetNear, targetFar }, hitOrder);

        var checkNear = new CheckCollisionCommand(
            targetNear,
            grid.Object,
            classifier.Object,
            adapterFactory,
            (_, target) => new ActionCommand(() => hitOrder.Add(target)),
            frame);

        checkNear.Execute();

        Assert.Equal(2, hitOrder.Count);
    }

    [Fact]
    public void CheckCollisionCommand_UsesCompletedTickSegmentForAlreadyMovedCandidate()
    {
        var shipA = new GameObject();
        var shipB = new GameObject();
        var frame = new CollisionFrame();

        frame.BeginObjectStep(shipA, new Vector(new[] { 0, 0 }));
        frame.CompleteObjectStep(shipA, new Vector(new[] { 2, 0 }), new Vector(new[] { 2, 0 }));

        var grid = new Mock<INeighborhoodGrid>();
        grid.Setup(g => g.GetCandidates(shipB)).Returns(new IUObject[] { shipA });

        Vector? observedPosA = null;
        Vector? observedSpeedA = null;
        var classifier = new Mock<ICollisionClassifier>();
        classifier.Setup(c => c.HasCollision(It.IsAny<ICollidable>(), It.IsAny<ICollidable>()))
            .Callback<ICollidable, ICollidable>((_, second) =>
            {
                observedPosA = second.Position;
                observedSpeedA = second.Speed;
            })
            .Returns(false);

        var checkB = new CheckCollisionCommand(
            shipB,
            grid.Object,
            classifier.Object,
            o => ReferenceEquals(o, shipA)
                ? CreateCollidable(2, 0, 2, 0)
                : CreateCollidable(1, 0, 0, 0),
            (_, _) => new EmptyCommand(),
            frame);

        checkB.Execute();

        Assert.Equal(new Vector(new[] { 0, 0 }), observedPosA);
        Assert.Equal(new Vector(new[] { 2, 0 }), observedSpeedA);
    }

    [Fact]
    public void UpdateNeighborhoodCommand_ValidatesAndUpdatesGridAndInvokesCallback()
    {
        var obj = new GameObject();
        var grid = new Mock<INeighborhoodGrid>();
        var frame = new CollisionFrame();
        Func<IUObject, ICollidable> adapterFactory = _ => CreateCollidable(5, 6, 2, 1);

        Assert.Throws<ArgumentNullException>(() => new UpdateNeighborhoodCommand(null!, grid.Object));
        Assert.Throws<ArgumentNullException>(() => new UpdateNeighborhoodCommand(obj, null!));

        var simpleCommand = new UpdateNeighborhoodCommand(obj, grid.Object);
        simpleCommand.Execute();
        grid.Verify(g => g.Update(obj), Times.Once);

        var frameCommand = new UpdateNeighborhoodCommand(
            obj,
            grid.Object,
            target =>
            {
                var collidable = adapterFactory(target);
                frame.CompleteObjectStep(target, collidable.Position, collidable.Speed);
            });
        frameCommand.Execute();
        grid.Verify(g => g.Update(obj), Times.Exactly(2));
        Assert.True(frame.TryGetCompletedSegment(obj, out var segment));
        Assert.Equal(new MovementSegment(new Vector(new[] { 3, 5 }), new Vector(new[] { 5, 6 })), segment);
    }
}
