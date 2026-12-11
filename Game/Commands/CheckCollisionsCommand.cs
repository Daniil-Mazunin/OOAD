namespace Game;

public class CheckCollisionsCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly ICollidable _collidable;
    private readonly ISpatialIndex _spatialIndex;
    private readonly Func<IUObject, IUObject, ICommand> _createCheckCollisionCommand;
    private readonly IEqualityComparer<IUObject> _comparer;

    public CheckCollisionsCommand(
        IUObject gameObject,
        ICollidable collidable,
        ISpatialIndex spatialIndex,
        Func<IUObject, IUObject, ICommand> createCheckCollisionCommand,
        IEqualityComparer<IUObject>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(collidable);
        ArgumentNullException.ThrowIfNull(spatialIndex);
        ArgumentNullException.ThrowIfNull(createCheckCollisionCommand);

        _gameObject = gameObject;
        _collidable = collidable;
        _spatialIndex = spatialIndex;
        _createCheckCollisionCommand = createCheckCollisionCommand;
        _comparer = comparer ?? ReferenceEqualityComparer.Instance;
    }

    public void Execute()
    {
        if (!_spatialIndex.ContainsObject(_gameObject))
        {
            return;
        }

        var candidates = _spatialIndex.FindIntersectingObjects(_collidable.Bounds);

        foreach (var candidate in candidates)
        {
            if (!_spatialIndex.ContainsObject(_gameObject))
            {
                break;
            }

            if (_spatialIndex.ContainsObject(candidate) && !_comparer.Equals(candidate, _gameObject))
            {
                _createCheckCollisionCommand(_gameObject, candidate).Execute();
            }
        }
    }
}
