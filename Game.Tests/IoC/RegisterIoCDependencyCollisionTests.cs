using Xunit;

namespace Game.Tests;

public class RegisterIoCDependencyCollisionTests : IDisposable
{
    private readonly object _scope;

    public RegisterIoCDependencyCollisionTests()
    {
        new InitCommand().Execute();
        _scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();

        new RegisterIoCDependencyPropertyCommands().Execute();
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterDependencyCommandInjectableCommand().Execute();
        new RegisterIoCDependencySendCommand().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();
        new RegisterIoCDependencyMacroMoveRotate().Execute();
        new RegisterIoCDependencyExceptionHandling().Execute();
        new RegisterIoCDependencyCollision(fatMargin: 10).Execute();
        new RegisterIoCDependencyMoveCollision().Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IMovingObject",
            (object[] args) => (object)new MovingObjectTestAdapter((IUObject)args[0])).Execute();
    }

    public void Dispose()
    {
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();
    }

    [Fact]
    public void MacroMove_WithAabbTree_DetectsCollisionAcrossHeterogeneousObjects()
    {
        var collisions = new List<(IUObject, IUObject)>();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Collide",
            (object[] args) => (ICommand)new ActionCommand(() =>
                collisions.Add(((IUObject)args[0], (IUObject)args[1])))).Execute();

        var asteroid = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 1000, 0 }),
            ["Speed"] = new Vector(new[] { 0, 0 }),
            ["Radius"] = 200
        });
        var ship = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 790, 0 }),
            ["Speed"] = new Vector(new[] { 5, 0 }),
            ["Radius"] = 3
        });

        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", asteroid).Execute();
        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", ship).Execute();

        Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();
        Assert.Empty(collisions);

        Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();

        Assert.Single(collisions);
        Assert.Same(ship, collisions[0].Item1);
        Assert.Same(asteroid, collisions[0].Item2);
    }

    [Fact]
    public void LeaveCollisionTree_PreventsFurtherCollisions()
    {
        var collisions = new List<(IUObject, IUObject)>();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Collide",
            (object[] args) => (ICommand)new ActionCommand(() =>
                collisions.Add(((IUObject)args[0], (IUObject)args[1])))).Execute();

        var target = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 10, 0 }),
            ["Radius"] = 5
        });
        var ship = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Speed"] = new Vector(new[] { 4, 0 }),
            ["Radius"] = 4
        });

        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", target).Execute();
        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", ship).Execute();
        Ioc.Resolve<ICommand>("Commands.LeaveCollisionTree", target).Execute();

        Ioc.Resolve<ICommand>("Macro.Move", ship).Execute();
        Assert.Empty(collisions);
    }

    [Fact]
    public void StartCommand_WithMoveStep_RunsInGameLoopAndStopsOnCollision()
    {
        var queue = new CommandQueue();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver",
            (object[] _) => (IMessageReceiver)queue).Execute();

        var collisionDetected = false;
        var ship = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Radius"] = 4
        });
        var target = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 10, 0 }),
            ["Radius"] = 4
        });

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Collide",
            (object[] args) => (ICommand)new ActionCommand(() =>
            {
                collisionDetected = true;
                new StopCommand(new StopableTestAdapter((IUObject)args[0], "MoveStep")).Execute();
            })).Execute();

        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", target).Execute();

        new StartCommand(new StartableTestAdapter(
            ship,
            "MoveStep",
            new Dictionary<string, object>
            {
                ["Speed"] = new Vector(new[] { 2, 0 })
            })).Execute();

        var registry = Ioc.Resolve<IExceptionHandlerRegistry>("Exceptions.Registry");
        new GameLoopCommand(queue, _scope, registry).Execute();

        Assert.True(collisionDetected);
        Assert.Equal(new Vector(new[] { 2, 0 }), (Vector)ship["Position"]);
    }

    [Fact]
    public void RegisterIoCDependencyCollision_DoesNotOverwriteMoveSpecs_AndValidatesAdapterTypes()
    {
        var isolatedScope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", isolatedScope).Execute();

        var customMoveSpec = new[] { "Commands.CustomMove" };
        Ioc.Resolve<ICommand>("IoC.Register", "Specs.Move", (object[] _) => customMoveSpec).Execute();

        new RegisterIoCDependencyCollision(fatMargin: 5).Execute();

        Assert.Same(customMoveSpec, Ioc.Resolve<string[]>("Specs.Move"));

        var validA = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Radius"] = 5
        });
        var validB = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 100, 0 }),
            ["Radius"] = 5
        });

        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", validA).Execute();
        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", validB).Execute();
        Ioc.Resolve<ICommand>("Commands.CheckCollisions", validA).Execute();

        var invalidTypeObj = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = "not-a-vector",
            ["Radius"] = 5
        });
        Assert.Throws<InvalidOperationException>(() =>
            Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", invalidTypeObj).Execute());

        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();
    }

    [Fact]
    public void CheckAllCollisions_ThroughIoC_DeduplicatesSymmetricCollisions()
    {
        var collisions = new List<(IUObject, IUObject)>();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Collide",
            (object[] args) => (ICommand)new ActionCommand(() =>
                collisions.Add(((IUObject)args[0], (IUObject)args[1])))).Execute();

        var first = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 0, 0 }),
            ["Radius"] = 5
        });
        var second = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 6, 0 }),
            ["Radius"] = 5
        });

        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", first).Execute();
        Ioc.Resolve<ICommand>("Commands.UpdateCollisionTree", second).Execute();

        Ioc.Resolve<ICommand>("Commands.CheckAllCollisions", new IUObject[] { first, second }).Execute();

        Assert.Single(collisions);
    }

    private sealed class MovingObjectTestAdapter(IUObject gameObject) : IMovingObject
    {
        public Vector Position
        {
            get => (Vector)gameObject["Position"];
            set => gameObject["Position"] = value;
        }

        public Vector Speed => (Vector)gameObject["Speed"];
    }

    private sealed class StartableTestAdapter(
        IUObject gameObject,
        string commandName,
        IReadOnlyDictionary<string, object> parameters) : IStartable
    {
        public IUObject GameObject => gameObject;
        public string CommandName => commandName;
        public IReadOnlyDictionary<string, object> Parameters => parameters;
    }

    private sealed class StopableTestAdapter(IUObject gameObject, string commandName) : IStopable
    {
        public IUObject GameObject => gameObject;
        public string CommandName => commandName;
    }
}
