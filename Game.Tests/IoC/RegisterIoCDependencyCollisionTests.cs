using Moq;
using Xunit;

namespace Game.Tests;

public class RegisterIoCDependencyCollisionTests : IDisposable
{
    private const string TestCollisionDataset = """
        VERSION 1
        MAX_SPEED 4
        SHAPES 3
        SHAPE 0 Ship
        BOUNDS 0 0 -1 0 1 1
        BOUNDS 0 1 -1 -1 1 1
        BOUNDS 0 2 -1 -1 0 1
        BOUNDS 0 3 -1 -1 1 1
        BOUNDS 0 4 -1 -1 1 0
        BOUNDS 0 5 -1 -1 1 1
        BOUNDS 0 6 0 -1 1 1
        BOUNDS 0 7 -1 -1 1 1
        SHAPE 1 Torpedo
        BOUNDS 1 0 0 0 0 0
        BOUNDS 1 1 0 0 0 0
        BOUNDS 1 2 0 0 0 0
        BOUNDS 1 3 0 0 0 0
        BOUNDS 1 4 0 0 0 0
        BOUNDS 1 5 0 0 0 0
        BOUNDS 1 6 0 0 0 0
        BOUNDS 1 7 0 0 0 0
        SHAPE 2 Asteroid
        BOUNDS 2 0 0 0 1 1
        BOUNDS 2 1 -1 0 1 1
        BOUNDS 2 2 -1 0 0 1
        BOUNDS 2 3 -1 -1 0 1
        BOUNDS 2 4 -1 -1 0 0
        BOUNDS 2 5 -1 -1 1 0
        BOUNDS 2 6 0 -1 1 0
        BOUNDS 2 7 0 -1 1 1
        C 0 0 1 4 -4 0 2 0 3 0
        C 0 0 1 0 2 -2 0 0
        C 1 4 2 0 2 0 -4 0 -3 0 -2 0 -1 0
        """;

    public RegisterIoCDependencyCollisionTests()
    {
        new InitCommand().Execute();
        var testScope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", testScope).Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    private sealed class MovingObjectAdapter(IUObject gameObject) : IMovingObject
    {
        public Vector Position
        {
            get => (Vector)gameObject["Position"];
            set => gameObject["Position"] = value;
        }

        public Vector Speed => (Vector)gameObject["Speed"];
    }

    private sealed class TestCollidableAdapter(IUObject gameObject) : ICollidable
    {
        public Vector Position => (Vector)gameObject["Position"];
        public Vector Speed => (Vector)gameObject["Speed"];
        public string Shape => (string)gameObject["Shape"];
        public Angle Angle => (Angle)gameObject["Angle"];
    }

    [Fact]
    public void Constructor_InvalidArguments_ThrowExpectedExceptions()
    {
        var mockClassifier = new Mock<ICollisionClassifier>().Object;

        Assert.Throws<ArgumentException>(() => new RegisterIoCDependencyCollision(" "));
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencyCollision((ICollisionClassifier)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegisterIoCDependencyCollision(mockClassifier, 0));
    }

    [Fact]
    public void MacroMove_DefersFileLoad_HandlesHundredsOfObjects_AndMaintainsTickSync()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"collision_ioc_{Guid.NewGuid():N}.txt");

        try
        {
            new RegisterIoCDependencyMacroCommand().Execute();
            new RegisterIoCDependencyMacroMoveRotate().Execute();
            new RegisterIoCDependencyMoveCommand().Execute();
            new RegisterIoCDependencyCollision(
                tempFile,
                cellSize: 16,
                obj => !obj.TryGetValue("Destroyed", out var d) || d is not true).Execute();

            var lazyClassifier = (LazyCollisionClassifier)Ioc.Resolve<ICollisionClassifier>("Collision.Classifier");
            Assert.False(lazyClassifier.IsLoaded);

            File.WriteAllText(tempFile, TestCollisionDataset);
            Assert.False(lazyClassifier.IsLoaded);

            Ioc.Resolve<ICommand>(
                "IoC.Register",
                "Adapters.IMovingObject",
                (object[] args) => new MovingObjectAdapter((IUObject)args[0])).Execute();

            Ioc.Resolve<ICommand>(
                "IoC.Register",
                "Adapters.ICollidable",
                (object[] args) => new TestCollidableAdapter((IUObject)args[0])).Execute();

            var detectedCollisions = new List<(IUObject First, IUObject Second)>();
            Ioc.Resolve<ICommand>(
                "IoC.Register",
                "Commands.Collision",
                (object[] args) => new ActionCommand(() =>
                    detectedCollisions.Add(((IUObject)args[0], (IUObject)args[1])))).Execute();

            var grid = Ioc.Resolve<INeighborhoodGrid>("Collision.NeighborhoodGrid");

            for (var i = 0; i < 500; i++)
            {
                var asteroid = new GameObject(new Dictionary<string, object>
                {
                    ["Position"] = new Vector(new[] { 100 + (i % 25) * 20, 100 + (i / 25) * 20 }),
                    ["Speed"] = new Vector(new[] { 0, 0 }),
                    ["Shape"] = "Asteroid",
                    ["Angle"] = new Angle(0)
                });
                grid.Update(asteroid);
            }

            Assert.True(lazyClassifier.IsLoaded);

            var ship = new GameObject(new Dictionary<string, object>
            {
                ["Position"] = new Vector(new[] { 0, 0 }),
                ["Speed"] = new Vector(new[] { 2, 0 }),
                ["Shape"] = "Ship",
                ["Angle"] = new Angle(0)
            });
            grid.Update(ship);

            Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();

            Assert.Empty(detectedCollisions);
            Assert.Equal(new Vector(new[] { 2, 0 }), ship["Position"]);

            var torpedo = new GameObject(new Dictionary<string, object>
            {
                ["Position"] = new Vector(new[] { 4, 0 }),
                ["Speed"] = new Vector(new[] { -2, 0 }),
                ["Shape"] = "Torpedo",
                ["Angle"] = new Angle(4)
            });
            grid.Update(torpedo);

            Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();

            Assert.Single(detectedCollisions);
            Assert.Same(ship, detectedCollisions[0].First);
            Assert.Same(torpedo, detectedCollisions[0].Second);

            Ioc.Resolve<ICommand>("Macro.Move", torpedo).Execute();
            Assert.Single(detectedCollisions);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void MacroMove_SequentialObjectsInSameTick_UseConsistentTickSegments()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(TestCollisionDataset));
        var classifier = CollisionTreeClassifier.Load(stream);

        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterIoCDependencyMacroMoveRotate().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();
        new RegisterIoCDependencyCollision(classifier, cellSize: 16).Execute();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Adapters.IMovingObject",
            (object[] args) => new MovingObjectAdapter((IUObject)args[0])).Execute();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Adapters.ICollidable",
            (object[] args) => new TestCollidableAdapter((IUObject)args[0])).Execute();

        var collisions = new List<(IUObject First, IUObject Second)>();
        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Commands.Collision",
            (object[] args) => new ActionCommand(() =>
                collisions.Add(((IUObject)args[0], (IUObject)args[1])))).Execute();

        var grid = Ioc.Resolve<INeighborhoodGrid>("Collision.NeighborhoodGrid");

        var ship = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Speed"] = new Vector(new[] { 0, 2 }),
            ["Shape"] = "Ship",
            ["Angle"] = new Angle(0)
        });
        var torpedo = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Speed"] = new Vector(new[] { 2, 0 }),
            ["Shape"] = "Torpedo",
            ["Angle"] = new Angle(0)
        });

        grid.Update(ship);
        grid.Update(torpedo);

        Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();
        Ioc.Resolve<ICommand>("Macro.Move", torpedo).Execute();

        Assert.Single(collisions);
    }
}
