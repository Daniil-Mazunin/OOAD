using System.Collections.Frozen;

namespace Game;

internal sealed class PreparedCollisionClassifier(
    CollisionSpeedLimit limit,
    FrozenDictionary<ShapePair, OrientedCollisionTree> pairs) : IBoundedCollisionClassifier
{
    internal FrozenDictionary<ShapePair, OrientedCollisionTree> Pairs { get; } = pairs;

    public ulong SearchReach { get; } =
        pairs.Values.Select(pair => ReachFor(pair.MaximumScaledMagnitude, limit.Maximum)).DefaultIfEmpty().Max();

    public bool Intersects(string firstShape, string secondShape, RelativeMotion motion)
    {
        var pair = new ShapePair(firstShape, secondShape);
        limit.Validate(motion.Velocity);
        return Pairs.GetValueOrDefault(pair)?.Intersects(motion) ?? false;
    }

    private static ulong ReachFor(Int128 scaledMagnitude, int maximumSpeed)
    {
        var reach = (scaledMagnitude + 1) / 2 + 2 * (Int128)maximumSpeed;
        return (ulong)Int128.Min(reach, ulong.MaxValue);
    }
}

internal sealed class OrientedCollisionTree(CellCollisionTree tree, bool reversed)
{
    private readonly int _direction = 1 - 2 * Convert.ToInt32(reversed);

    internal int CellCount => tree.CellCount;
    internal Int128 MaximumScaledMagnitude => tree.MaximumScaledMagnitude;
    internal bool Intersects(RelativeMotion motion) => tree.Intersects(motion, _direction);
    internal void VisitCells(Action<MinkowskiCell> visit) =>
        tree.VisitCells(cell => visit(new(_direction * cell.X, _direction * cell.Y)));
}
