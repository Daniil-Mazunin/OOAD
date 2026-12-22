using System.Buffers;

namespace Game;

public sealed class CollisionChecks(
    IUObject subject,
    ICollisionBody source,
    ICollisionCandidates candidates,
    Func<long> candidateVersion,
    IEqualityComparer<IUObject> identity,
    Func<IUObject, ICollisionBody> adapt,
    Func<IBoundedCollisionClassifier> captureClassifier,
    Func<IUObject, bool> isActive,
    ICollisionReactions reactions)
{
    private readonly record struct NeighborCheck(IUObject Handle, ICollisionBody Body)
    {
        public (IUObject Target, string Shape, bool Intersects) Evaluate(
            CollisionStep step, string sourceShape, ICollisionClassifier classifier)
        {
            var shape = Body.Shape;
            var motion = RelativeMotion.Between(step, Body.Position, Body.Velocity);
            return (Handle, shape, classifier.Intersects(sourceShape, shape, motion));
        }
    }

    private ((long Version, ulong Reach) Key, IReadOnlyList<NeighborCheck> Neighbors)? _cached;

    public void Check(CollisionStep step)
    {
        var classifier = captureClassifier();
        var key = (candidateVersion(), classifier.SearchReach);
        var cached = _cached.GetValueOrDefault();
        IReadOnlyList<NeighborCheck>? cachedNeighbors = null;
        _ = cached.Key == key && (cachedNeighbors = cached.Neighbors) is not null;
        var neighbors = cachedNeighbors ?? Rebuild(key, step.End);
        var sourceShape = source.Shape;
        var pool = ArrayPool<(IUObject Target, string Shape, bool Intersects)>.Shared;
        var contacts = pool.Rent(neighbors.Count);
        try
        {
            var count = neighbors
                .Select(neighbor => neighbor.Evaluate(step, sourceShape, classifier))
                .Where(contact => contact.Intersects)
                .Aggregate(0, (index, contact) => { contacts[index] = contact; return index + 1; });
            _ = contacts.Take(count).Aggregate(0, (total, contact) => total + Convert.ToInt32(
                isActive(subject) && isActive(contact.Target) && React(sourceShape, contact.Shape, contact.Target)));
        }
        finally
        {
            pool.Return(contacts, clearArray: true);
        }
    }

    private bool React(string sourceShape, string targetShape, IUObject target)
    {
        reactions.React(sourceShape, targetShape, subject, target);
        return true;
    }

    private IReadOnlyList<NeighborCheck> Rebuild((long Version, ulong Reach) key, CollisionVector position)
    {
        var neighbors = candidates.At(position, key.Reach)
            .Where(candidate => !identity.Equals(candidate, subject))
            .Select(candidate => new NeighborCheck(candidate, adapt(candidate)))
            .ToArray();
        _cached = (key, neighbors);
        return neighbors;
    }
}
