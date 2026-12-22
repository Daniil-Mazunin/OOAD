using Moq;
using System.Collections.Immutable;

namespace Game.Tests.Collisions;

public abstract class CollisionMovementScope : IDisposable
{
    protected const string Operation = "MoveWithCollisions";
    protected readonly object Parent;
    protected readonly CommandQueue Queue = new();
    protected readonly CollisionGrid Grid;
    protected readonly CollisionReactionTable Reactions = new((_, _) => { });
    protected readonly IDictionary<IUObject, IMovingObject> Bodies = new Dictionary<IUObject, IMovingObject>();
    protected CollisionMovementScope(int cellSize = 12)
    {
        Grid = new(cellSize, ReferenceEqualityComparer.Instance);
        new InitCommand().Execute();
        Parent = Ioc.Resolve<object>("IoC.Scope.Create");
        SetScope(Parent);
        new RegisterIoCDependencyActionsStart().Execute();
        new RegisterIoCDependencyActionsStop().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterDependencyCommandInjectableCommand().Execute();
        new RegisterIoCDependencySendCommand().Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.CommandsReceiver", (object[] _) => Queue).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IMovingObject",
            (object[] arguments) => Bodies[(IUObject)arguments[0]]).Execute();
        SetScope(Ioc.Resolve<object>("IoC.Scope.Create"));
        var limit = new CollisionSpeedLimit(10);
        var states = new CollisionStateTable(limit);
        states.RegisterShapes("Point", "Point", [default], [default]);
        new RegisterIoCDependencyCollisionMovement(
            Grid.Update, Grid, () => Grid.Version, states.Capture, Grid.IsActive, Grid.GetMovementLifetime, Reactions, ReferenceEqualityComparer.Instance,
            body => new MovingCollisionBody(Bodies[body], "Point")).Execute();
    }

    public void Dispose() => Ioc.Resolve<ICommand>("IoC.Scope.Current.Clear").Execute();

    protected static void SetScope(object scope) =>
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", scope).Execute();

    protected static void Start(IUObject body) =>
        Ioc.Resolve<ICommand>("Actions.Start", new MovementOrder(body)).Execute();

    protected static void Stop(IUObject body) =>
        Ioc.Resolve<ICommand>("Actions.Stop", new MovementOrder(body)).Execute();

    protected ICommand NextTick()
    {
        Assert.True(Queue.TryDequeue(out var tick));
        return tick!;
    }

    protected IUObject AddBody(int x, int dx, bool index = true)
    {
        var handle = new GameObject();
        var body = new Mock<IMovingObject>();
        body.SetupProperty(value => value.Position, new Vector([x, 0]));
        body.SetupGet(value => value.Speed).Returns(new Vector([dx, 0]));
        Bodies.Add(handle, body.Object);
        if (index) Grid.Update(handle, new(x, 0));
        return handle;
    }
    private sealed record MovementOrder(IUObject GameObject) : IStartable, IStopable
    {
        public string CommandName => Operation;
        public IReadOnlyDictionary<string, object> Parameters => ImmutableDictionary<string, object>.Empty;
    }
}
