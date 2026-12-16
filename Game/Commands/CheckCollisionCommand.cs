namespace Game;

public class CheckCollisionCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly INeighborhoodGrid _neighborhoodGrid;
    private readonly ICollisionClassifier _classifier;
    private readonly Func<IUObject, ICollidable> _collidableFactory;
    private readonly Func<IUObject, IUObject, ICommand> _collisionCommandFactory;
    private readonly CollisionFrame _collisionFrame;
    private readonly Func<IUObject, bool> _isActive;

    public CheckCollisionCommand(
        IUObject gameObject,
        INeighborhoodGrid neighborhoodGrid,
        ICollisionClassifier classifier,
        Func<IUObject, ICollidable> collidableFactory,
        Func<IUObject, IUObject, ICommand> collisionCommandFactory,
        CollisionFrame collisionFrame,
        Func<IUObject, bool>? isActive = null)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(neighborhoodGrid);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(collidableFactory);
        ArgumentNullException.ThrowIfNull(collisionCommandFactory);
        ArgumentNullException.ThrowIfNull(collisionFrame);

        _gameObject = gameObject;
        _neighborhoodGrid = neighborhoodGrid;
        _classifier = classifier;
        _collidableFactory = collidableFactory;
        _collisionCommandFactory = collisionCommandFactory;
        _collisionFrame = collisionFrame;
        _isActive = isActive ?? (_ => true);
    }

    public void Execute()
    {
        if (!_isActive(_gameObject)) return;

        var currentBase = _collidableFactory(_gameObject);
        _collisionFrame.BeginObjectStep(_gameObject, currentBase.Position);
        var current = WrapForTick(_gameObject, currentBase);
        var currentBounds = _classifier.GetBounds(current.Shape, current.Angle);

        var hits = _neighborhoodGrid.GetCandidates(_gameObject)
            .Where(c => !ReferenceEquals(c, _gameObject) && _isActive(c) && !_collisionFrame.IsPairReported(_gameObject, c))
            .Select(c => (Candidate: c, Collidable: WrapForTick(c, _collidableFactory(c))))
            .Where(x => _classifier.HasCollision(current, x.Collidable))
            .OrderBy(x => ContactOrder(current, currentBounds, x.Collidable, _classifier.GetBounds(x.Collidable.Shape, x.Collidable.Angle)))
            .ToArray();

        foreach (var hit in hits)
        {
            if (!_isActive(_gameObject)) break;
            if (!_isActive(hit.Candidate) || _collisionFrame.IsPairReported(_gameObject, hit.Candidate)) continue;

            _collisionFrame.MarkPairReported(_gameObject, hit.Candidate);
            _collisionCommandFactory(_gameObject, hit.Candidate).Execute();
        }
    }

    private SegmentCollidable WrapForTick(IUObject obj, ICollidable baseCollidable) =>
        new(baseCollidable, _collisionFrame.GetSegmentForTick(obj, baseCollidable));

    private static (double Time, long DistanceSq) ContactOrder(ICollidable a, DiscreteBounds bA, ICollidable b, DiscreteBounds bB)
    {
        int dx = b.Position[0] - a.Position[0];
        int dy = b.Position[1] - a.Position[1];
        int dvx = b.Speed[0] - a.Speed[0];
        int dvy = b.Speed[1] - a.Speed[1];
        return (bA.ContactTime(bB, dx, dy, dvx, dvy), (long)dx * dx + (long)dy * dy);
    }

    private sealed class SegmentCollidable(ICollidable inner, MovementSegment segment) : ICollidable
    {
        public Vector Position => segment.Start;
        public Vector Speed { get; } = segment.DeltaVector;
        public string Shape => inner.Shape;
        public Angle Angle => inner.Angle;
    }
}
