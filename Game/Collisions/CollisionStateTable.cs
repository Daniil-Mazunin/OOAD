using System.Collections.Frozen;

namespace Game;

public sealed class CollisionStateTable
{
    private readonly Lock _gate = new();
    private readonly CollisionSpeedLimit _limit;
    private PreparedCollisionClassifier _classifier;

    public CollisionStateTable(CollisionSpeedLimit limit)
    {
        ArgumentNullException.ThrowIfNull(limit);
        _limit = limit;
        _classifier = new(limit, FrozenDictionary<ShapePair, OrientedCollisionTree>.Empty);
    }

    public ulong SearchReach => Capture().SearchReach;
    public IBoundedCollisionClassifier Capture() => CapturePrepared();

    internal int MaximumSpeed => _limit.Maximum;
    internal PreparedCollisionClassifier CapturePrepared() => Volatile.Read(ref _classifier);

    public void RegisterShapes(string firstShape, string secondShape,
        IEnumerable<CollisionVector> source, IEnumerable<CollisionVector> target) =>
        RegisterTrees([(new ShapePair(firstShape, secondShape), CellCollisionTree.Between(source, target))]);

    internal void RegisterTrees(IEnumerable<(ShapePair Pair, CellCollisionTree Tree)> registrations)
    {
        var entries = registrations.ToList();
        lock (_gate)
        {
            var pairs = _classifier.Pairs.ToDictionary();
            entries.ForEach(entry => AddOrientations(pairs, entry.Pair, entry.Tree));
            Volatile.Write(ref _classifier, new PreparedCollisionClassifier(_limit, pairs.ToFrozenDictionary()));
        }
    }

    public bool Intersects(string firstShape, string secondShape, RelativeMotion motion) =>
        Capture().Intersects(firstShape, secondShape, motion);

    private static void AddOrientations(Dictionary<ShapePair, OrientedCollisionTree> pairs,
        ShapePair pair, CellCollisionTree tree)
    {
        pairs[pair.Reverse()] = new(tree, reversed: true);
        pairs[pair] = new(tree, reversed: false);
    }
}
