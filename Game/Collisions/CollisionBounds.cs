using System.Numerics;

namespace Game;

internal readonly record struct MinkowskiCell(Int128 X, Int128 Y)
{
    internal (Int128, Int128) HorizontalOrder => (X, Y);
    internal (Int128, Int128) VerticalOrder => (Y, X);

    internal static IEnumerable<MinkowskiCell> Difference(
        IEnumerable<CollisionVector> source, IEnumerable<CollisionVector> target)
    {
        var sourceCells = ReadShape(source, nameof(source));
        var targetCells = ReadShape(target, nameof(target));
        return from a in sourceCells
               from b in targetCells
               select new MinkowskiCell((Int128)b.X - a.X, (Int128)b.Y - a.Y);
    }

    internal static MinkowskiCell[] SortDistinct(IEnumerable<MinkowskiCell> cells) =>
        SortDistinct(cells, cell => cell.HorizontalOrder);

    private static T[] SortDistinct<T>(IEnumerable<T> cells, Func<T, (Int128, Int128)> order) =>
        cells.Distinct().OrderBy(order).ToArray();

    private static CollisionVector[] ReadShape(IEnumerable<CollisionVector> cells, string parameter)
    {
        ArgumentNullException.ThrowIfNull(cells, parameter);
        var distinct = SortDistinct(cells, cell => (cell.X, cell.Y));
        ArgumentOutOfRangeException.ThrowIfZero(distinct.Length, parameter);
        return distinct;
    }
}

internal readonly record struct CollisionBounds(Int128 MinX, Int128 MaxX, Int128 MinY, Int128 MaxY)
{
    internal Int128 Width => MaxX - MinX;
    internal Int128 Height => MaxY - MinY;
    internal MinkowskiCell MinimumCell => new((MinX + 1) / 2, (MinY + 1) / 2);

    internal static CollisionBounds Enclosing(MinkowskiCell left, MinkowskiCell right, MinkowskiCell bottom, MinkowskiCell top) =>
        new(2 * left.X - 1, 2 * right.X + 1, 2 * bottom.Y - 1, 2 * top.Y + 1);

    internal Int128 MaximumMagnitude => Int128.Max(
        Int128.Max(Int128.Abs(MinX), Int128.Abs(MaxX)), Int128.Max(Int128.Abs(MinY), Int128.Abs(MaxY)));

    internal bool Intersects((Int128 X, Int128 Y) start, (Int128 X, Int128 Y) delta)
    {
        var x = ClipAxis(MinX, MaxX, start.X, delta.X);
        var y = ClipAxis(MinY, MaxY, start.Y, delta.Y);
        return x.Entry <= x.Exit && y.Entry <= y.Exit &&
            (BigInteger)x.Entry * y.Denominator <= (BigInteger)y.Exit * x.Denominator &&
            (BigInteger)y.Entry * x.Denominator <= (BigInteger)x.Exit * y.Denominator;
    }

    private static (Int128 Entry, Int128 Exit, Int128 Denominator) ClipAxis(
        Int128 min, Int128 max, Int128 start, Int128 delta)
    {
        var direction = Int128.Sign(delta);
        var stationary = 1 - Math.Abs(direction);
        var outside = Convert.ToInt32(start < min || start > max);
        var denominator = Int128.Abs(delta) + stationary;
        var first = (min - start) * direction;
        var second = (max - start) * direction;
        return (Int128.Max(0, Int128.Min(first, second) + stationary * outside),
            Int128.Min(denominator, Int128.Max(first, second) + stationary * (1 - outside)), denominator);
    }
}
