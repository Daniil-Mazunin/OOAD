namespace Game;

public class RegisterIoCDependencyCollision : ICommand
{
    public const int DefaultCellSize = 16;

    private readonly ICollisionClassifier _classifier;
    private readonly int _cellSize;
    private readonly Func<IUObject, bool>? _isActive;

    public RegisterIoCDependencyCollision(
        string collisionFilePath,
        int cellSize = DefaultCellSize,
        Func<IUObject, bool>? isActive = null)
        : this(new LazyCollisionClassifier(collisionFilePath), cellSize, isActive)
    {
    }

    public RegisterIoCDependencyCollision(
        ICollisionClassifier classifier,
        int cellSize = DefaultCellSize,
        Func<IUObject, bool>? isActive = null)
    {
        ArgumentNullException.ThrowIfNull(classifier);
        if (cellSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be positive.");
        }

        _classifier = classifier;
        _cellSize = cellSize;
        _isActive = isActive;
    }

    public void Execute()
    {
        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Collision.Classifier",
            (object[] _) => _classifier).Execute();

        var frame = new CollisionFrame();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Collision.Frame",
            (object[] _) => frame).Execute();

        var grid = new SpatialNeighborhoodGrid(
            _cellSize,
            obj => (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", obj),
            (shapeId, angle) => Ioc.Resolve<ICollisionClassifier>("Collision.Classifier").GetBounds(shapeId, angle),
            obj => Ioc.Resolve<CollisionFrame>("Collision.Frame").TryGetCompletedSegment(obj, out var segment) ? segment : null);

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Collision.NeighborhoodGrid",
            (object[] _) => grid).Execute();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Commands.CheckCollision",
            (object[] args) => new CheckCollisionCommand(
                (IUObject)args[0],
                Ioc.Resolve<INeighborhoodGrid>("Collision.NeighborhoodGrid"),
                Ioc.Resolve<ICollisionClassifier>("Collision.Classifier"),
                obj => (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", obj),
                (first, second) => Ioc.Resolve<ICommand>("Commands.Collision", first, second),
                Ioc.Resolve<CollisionFrame>("Collision.Frame"),
                _isActive)).Execute();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Commands.UpdateNeighborhood",
            (object[] args) => new UpdateNeighborhoodCommand(
                (IUObject)args[0],
                Ioc.Resolve<INeighborhoodGrid>("Collision.NeighborhoodGrid"),
                obj =>
                {
                    var collidable = (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", obj);
                    Ioc.Resolve<CollisionFrame>("Collision.Frame")
                        .CompleteObjectStep(obj, collidable.Position, collidable.Speed);
                })).Execute();

        Ioc.Resolve<ICommand>(
            "IoC.Register",
            "Specs.Move",
            (object[] _) => new[]
            {
                "Commands.CheckCollision",
                "Commands.Move",
                "Commands.UpdateNeighborhood"
            }).Execute();
    }
}
