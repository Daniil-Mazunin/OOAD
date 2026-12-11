namespace Game;

public class RegisterIoCDependencyCollision : ICommand
{
    private const int DefaultFatMargin = 16;

    private readonly Func<ISpatialIndex> _createSpatialIndex;

    public RegisterIoCDependencyCollision(int fatMargin = DefaultFatMargin)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(fatMargin);
        _createSpatialIndex = () => new AabbTree(fatMargin);
    }

    public RegisterIoCDependencyCollision(ISpatialIndex spatialIndex)
    {
        ArgumentNullException.ThrowIfNull(spatialIndex);
        _createSpatialIndex = () => spatialIndex;
    }

    public void Execute()
    {
        var spatialIndex = _createSpatialIndex();

        Ioc.Resolve<ICommand>("IoC.Register", "Collision.SpatialIndex",
            (object[] _) => spatialIndex).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.ICollidable",
            (object[] args) => (object)new CircleCollidableObjectAdapter((IUObject)args[0])).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.ICircleCollidable",
            (object[] args) => (object)new CircleCollidableObjectAdapter((IUObject)args[0])).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Collision.Detector",
            (object[] _) => (Func<ICircleCollidable, ICircleCollidable, bool>)CheckCollisionCommand.CirclesIntersect).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CheckCollision",
            (object[] args) =>
            {
                var firstObj = (IUObject)args[0];
                var secondObj = (IUObject)args[1];
                var first = (ICircleCollidable)Ioc.Resolve<object>("Adapters.ICircleCollidable", firstObj);
                var second = (ICircleCollidable)Ioc.Resolve<object>("Adapters.ICircleCollidable", secondObj);
                var detector = Ioc.Resolve<Func<ICircleCollidable, ICircleCollidable, bool>>("Collision.Detector");

                return (ICommand)new CheckCollisionCommand(
                    first,
                    second,
                    detector,
                    () => Ioc.Resolve<ICommand>("Commands.Collide", firstObj, secondObj));
            }).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.UpdateCollisionTree",
            (object[] args) =>
            {
                var gameObject = (IUObject)args[0];
                var collidable = (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", gameObject);
                var index = Ioc.Resolve<ISpatialIndex>("Collision.SpatialIndex");
                return (ICommand)new UpdateCollisionTreeCommand(gameObject, collidable, index);
            }).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CheckCollisions",
            (object[] args) =>
            {
                var gameObject = (IUObject)args[0];
                var collidable = (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", gameObject);
                var index = Ioc.Resolve<ISpatialIndex>("Collision.SpatialIndex");
                return (ICommand)new CheckCollisionsCommand(
                    gameObject,
                    collidable,
                    index,
                    (first, second) => Ioc.Resolve<ICommand>("Commands.CheckCollision", first, second));
            }).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CheckAllCollisions",
            (object[] args) =>
            {
                var gameObjects = args.Length == 1 && args[0] is IEnumerable<IUObject> collection
                    ? collection
                    : args.Cast<IUObject>();
                var index = Ioc.Resolve<ISpatialIndex>("Collision.SpatialIndex");
                return (ICommand)new CheckAllCollisionsCommand(
                    gameObjects,
                    obj => (ICollidable)Ioc.Resolve<object>("Adapters.ICollidable", obj),
                    index,
                    (first, second) => Ioc.Resolve<ICommand>("Commands.CheckCollision", first, second));
            }).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.LeaveCollisionTree",
            (object[] args) => (ICommand)new LeaveCollisionTreeCommand(
                (IUObject)args[0],
                Ioc.Resolve<ISpatialIndex>("Collision.SpatialIndex"))).Execute();
    }

    private sealed class CircleCollidableObjectAdapter : ICircleCollidable
    {
        private readonly IUObject _gameObject;

        public CircleCollidableObjectAdapter(IUObject gameObject)
        {
            ArgumentNullException.ThrowIfNull(gameObject);
            _gameObject = gameObject;
        }

        public Vector Position => GetRequiredProperty<Vector>("Position");

        public int Radius => GetRequiredProperty<int>("Radius");

        public Aabb Bounds => Aabb.FromCenterAndRadius(Position, Radius);

        private T GetRequiredProperty<T>(string key)
        {
            if (!_gameObject.TryGetValue(key, out var value))
            {
                throw new KeyNotFoundException($"Property '{key}' not found.");
            }

            if (value is not T typedValue)
            {
                throw new InvalidOperationException(
                    $"Property '{key}' must be of type '{typeof(T).Name}', actual '{value?.GetType().Name ?? "null"}'.");
            }

            return typedValue;
        }
    }
}
