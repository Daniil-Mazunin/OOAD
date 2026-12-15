using System.Runtime.CompilerServices;

namespace Game;

public class CollisionFrame
{
    private readonly Dictionary<IUObject, Vector> _pendingStarts = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<IUObject, MovementSegment> _completedSegments = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<(IUObject First, IUObject Second)> _reportedPairs = new(new SymmetricPairComparer());

    public void BeginTick()
    {
        Reset();
    }

    public void BeginObjectStep(IUObject gameObject, Vector currentPosition)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(currentPosition);

        if (_completedSegments.ContainsKey(gameObject))
        {
            Reset();
        }

        _pendingStarts[gameObject] = currentPosition;
    }

    public MovementSegment CompleteObjectStep(IUObject gameObject, Vector endPosition, Vector speed)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(endPosition);
        ArgumentNullException.ThrowIfNull(speed);

        var start = _pendingStarts.Remove(gameObject, out var recordedStart)
            ? recordedStart
            : endPosition - speed;

        var segment = new MovementSegment(start, endPosition);
        _completedSegments[gameObject] = segment;
        return segment;
    }

    public bool TryGetCompletedSegment(IUObject gameObject, out MovementSegment segment)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        return _completedSegments.TryGetValue(gameObject, out segment);
    }

    public MovementSegment GetSegmentForTick(IUObject gameObject, ICollidable collidable)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(collidable);

        if (_completedSegments.TryGetValue(gameObject, out var completed))
        {
            return completed;
        }

        return new MovementSegment(collidable.Position, collidable.Position + collidable.Speed);
    }

    public bool IsPairReported(IUObject first, IUObject second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return _reportedPairs.Contains((first, second));
    }

    public void MarkPairReported(IUObject first, IUObject second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        _reportedPairs.Add((first, second));
    }

    public void Reset()
    {
        _pendingStarts.Clear();
        _completedSegments.Clear();
        _reportedPairs.Clear();
    }

    private sealed class SymmetricPairComparer : IEqualityComparer<(IUObject First, IUObject Second)>
    {
        public bool Equals((IUObject First, IUObject Second) x, (IUObject First, IUObject Second) y)
        {
            return (ReferenceEquals(x.First, y.First) && ReferenceEquals(x.Second, y.Second))
                || (ReferenceEquals(x.First, y.Second) && ReferenceEquals(x.Second, y.First));
        }

        public int GetHashCode((IUObject First, IUObject Second) obj)
        {
            return RuntimeHelpers.GetHashCode(obj.First) ^ RuntimeHelpers.GetHashCode(obj.Second);
        }
    }
}
