namespace Game;

public class CheckAllCollisionsCommand : ICommand
{
    private readonly IEnumerable<IUObject> _gameObjects;
    private readonly Func<IUObject, ICollidable> _resolveCollidable;
    private readonly ISpatialIndex _spatialIndex;
    private readonly Func<IUObject, IUObject, ICommand> _createCheckCollisionCommand;
    private readonly IEqualityComparer<IUObject> _comparer;

    public CheckAllCollisionsCommand(
        IEnumerable<IUObject> gameObjects,
        Func<IUObject, ICollidable> resolveCollidable,
        ISpatialIndex spatialIndex,
        Func<IUObject, IUObject, ICommand> createCheckCollisionCommand,
        IEqualityComparer<IUObject>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(gameObjects);
        ArgumentNullException.ThrowIfNull(resolveCollidable);
        ArgumentNullException.ThrowIfNull(spatialIndex);
        ArgumentNullException.ThrowIfNull(createCheckCollisionCommand);

        _gameObjects = gameObjects;
        _resolveCollidable = resolveCollidable;
        _spatialIndex = spatialIndex;
        _createCheckCollisionCommand = createCheckCollisionCommand;
        _comparer = comparer ?? ReferenceEqualityComparer.Instance;
    }

    public void Execute()
    {
        var checkedPairs = new HashSet<UnorderedObjectPair>();

        foreach (var gameObject in _gameObjects)
        {
            CheckObjectCandidates(gameObject, checkedPairs);
        }
    }

    private void CheckObjectCandidates(IUObject gameObject, HashSet<UnorderedObjectPair> checkedPairs)
    {
        if (!_spatialIndex.ContainsObject(gameObject))
        {
            return;
        }

        var collidable = _resolveCollidable(gameObject);
        var candidates = _spatialIndex.FindIntersectingObjects(collidable.Bounds);

        foreach (var candidate in candidates)
        {
            if (!_spatialIndex.ContainsObject(gameObject))
            {
                return;
            }

            if (ShouldCheckPair(gameObject, candidate, checkedPairs))
            {
                _createCheckCollisionCommand(gameObject, candidate).Execute();
            }
        }
    }

    private bool ShouldCheckPair(
        IUObject gameObject,
        IUObject candidate,
        HashSet<UnorderedObjectPair> checkedPairs)
    {
        if (!_spatialIndex.ContainsObject(candidate) || _comparer.Equals(gameObject, candidate))
        {
            return false;
        }

        return checkedPairs.Add(new UnorderedObjectPair(gameObject, candidate, _comparer));
    }

    private readonly struct UnorderedObjectPair : IEquatable<UnorderedObjectPair>
    {
        private readonly IUObject _first;
        private readonly IUObject _second;
        private readonly IEqualityComparer<IUObject> _comparer;

        public UnorderedObjectPair(IUObject first, IUObject second, IEqualityComparer<IUObject> comparer)
        {
            _first = first;
            _second = second;
            _comparer = comparer;
        }

        public bool Equals(UnorderedObjectPair other)
        {
            return (_comparer.Equals(_first, other._first) && _comparer.Equals(_second, other._second))
                || (_comparer.Equals(_first, other._second) && _comparer.Equals(_second, other._first));
        }

        public override bool Equals(object? obj)
        {
            return obj is UnorderedObjectPair other && Equals(other);
        }

        public override int GetHashCode()
        {
            return _comparer.GetHashCode(_first) ^ _comparer.GetHashCode(_second);
        }
    }
}
