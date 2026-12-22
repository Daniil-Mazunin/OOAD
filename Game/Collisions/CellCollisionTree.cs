namespace Game;

internal sealed class CellCollisionTree
{
    private sealed record Node(CollisionBounds Bounds, (Node Left, Node Right)? Children)
    {
        internal void VisitCells(Action<MinkowskiCell> visit)
        {
            Action<MinkowskiCell>? visitLeaf = null;
            _ = Children is null && (visitLeaf = visit) is not null;
            visitLeaf?.Invoke(Bounds.MinimumCell);
            Children?.Left.VisitCells(visit);
            Children?.Right.VisitCells(visit);
        }
    }

    private readonly Node _root;
    internal int CellCount { get; }
    internal Int128 MaximumScaledMagnitude => _root.Bounds.MaximumMagnitude;

    internal CellCollisionTree(IEnumerable<MinkowskiCell> cells)
    {
        var byX = MinkowskiCell.SortDistinct(cells);
        CellCount = byX.Length;
        ArgumentOutOfRangeException.ThrowIfZero(CellCount, nameof(cells));
        _root = Build(byX, byX.OrderBy(cell => cell.VerticalOrder).ToArray());
    }

    internal static CellCollisionTree Between(IEnumerable<CollisionVector> source, IEnumerable<CollisionVector> target)
        => new(MinkowskiCell.Difference(source, target));

    internal void VisitCells(Action<MinkowskiCell> visit) => _root.VisitCells(visit);

    internal bool Intersects(RelativeMotion motion, int direction)
    {
        var scale = (Int128)direction * 2;
        return Intersects(_root, (scale * motion.Start.X, scale * motion.Start.Y),
            (scale * motion.Velocity.X, scale * motion.Velocity.Y));
    }

    private static bool Intersects(Node node, (Int128 X, Int128 Y) start, (Int128 X, Int128 Y) delta) =>
        node.Bounds.Intersects(start, delta) && (node.Children is null ||
            Intersects(node.Children.Value.Left, start, delta) || Intersects(node.Children.Value.Right, start, delta));

    private static Node Build(MinkowskiCell[] byX, MinkowskiCell[] byY)
    {
        var bounds = CollisionBounds.Enclosing(byX[0], byX[^1], byY[0], byY[^1]);
        var middle = byX.Length / 2;
        (Node Left, Node Right)? children = null;
        _ = middle > 0 && (children = Split()).HasValue;
        return new(bounds, children);

        (Node Left, Node Right) Split()
        {
            var axis = Convert.ToInt32(bounds.Height > bounds.Width);
            var (primary, secondary) = new[] { (byX, byY), (byY, byX) }[axis];
            Func<MinkowskiCell, (Int128, Int128)>[] keys = [cell => cell.HorizontalOrder, cell => cell.VerticalOrder];
            var key = keys[axis];
            var pivot = key(primary[middle]);
            return (BuildPartition(primary.Take(middle), cell => key(cell).CompareTo(pivot) < 0),
                BuildPartition(primary.Skip(middle), cell => key(cell).CompareTo(pivot) >= 0));

            Node BuildPartition(IEnumerable<MinkowskiCell> partition, Func<MinkowskiCell, bool> contains)
            {
                var ordered = new[] { partition.ToArray(), secondary.Where(contains).ToArray() };
                return Build(ordered[axis], ordered[1 - axis]);
            }
        }
    }
}
