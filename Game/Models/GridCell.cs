namespace Game;

internal readonly record struct GridCell(Int128 X, Int128 Y)
{
    public static GridCell Containing(CollisionVector position, int size) =>
        new(FloorDivide(position.X, size), FloorDivide(position.Y, size));

    public static IEnumerable<GridCell> Neighborhood(
        GridCell center, int cellSize, ulong reach, IReadOnlyCollection<GridCell> occupied)
    {
        var radius = Int128.Max(1, ((Int128)reach + cellSize - 1) / cellSize);
        var side = 2 * radius + 1;
        Func<IEnumerable<GridCell>> offsets = () => Offsets(center, checked((int)radius), checked((int)side));
        Func<IEnumerable<GridCell>> occupiedCells = () =>
            occupied.Where(cell => Int128.Abs(cell.X - center.X) <= radius &&
                                   Int128.Abs(cell.Y - center.Y) <= radius);
        var searches = new[]
        {
            (Cost: side * Int128.Min(side, occupied.Count + 1L), Cells: offsets),
            (Cost: (Int128)occupied.Count, Cells: occupiedCells)
        };

        return searches.MinBy(search => search.Cost).Cells();
    }

    private static IEnumerable<GridCell> Offsets(GridCell center, int radius, int side) =>
        from dx in Enumerable.Range(-radius, side)
        from dy in Enumerable.Range(-radius, side)
        select new GridCell(center.X + dx, center.Y + dy);

    private static long FloorDivide(long coordinate, int size)
    {
        var (quotient, remainder) = Math.DivRem(coordinate, size);
        return quotient - Convert.ToInt64(remainder < 0);
    }
}
