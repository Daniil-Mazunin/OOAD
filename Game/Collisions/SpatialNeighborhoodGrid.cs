namespace Game;

public class SpatialNeighborhoodGrid : INeighborhoodGrid
{
    private readonly int _cellSize;
    private readonly Func<IUObject, ICollidable> _collidableFactory;
    private readonly Func<string, Angle, DiscreteBounds> _boundsProvider;
    private readonly Func<IUObject, MovementSegment?>? _completedSegmentProvider;
    private readonly Dictionary<GridPoint, HashSet<IUObject>> _cells = new();
    private readonly Dictionary<IUObject, GridPoint[]> _objectCells = new(ReferenceEqualityComparer.Instance);

    public SpatialNeighborhoodGrid(
        int cellSize,
        Func<IUObject, ICollidable> collidableFactory,
        Func<string, Angle, DiscreteBounds> boundsProvider,
        Func<IUObject, MovementSegment?>? completedSegmentProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);
        ArgumentNullException.ThrowIfNull(collidableFactory);
        ArgumentNullException.ThrowIfNull(boundsProvider);

        _cellSize = cellSize;
        _collidableFactory = collidableFactory;
        _boundsProvider = boundsProvider;
        _completedSegmentProvider = completedSegmentProvider;
    }

    public IReadOnlyCollection<IUObject> GetCandidates(IUObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        return GetCoveredCells(gameObject)
            .SelectMany(cell => _cells.TryGetValue(cell, out var set) ? set : Enumerable.Empty<IUObject>())
            .Where(candidate => !ReferenceEquals(candidate, gameObject))
            .ToHashSet<IUObject>(ReferenceEqualityComparer.Instance);
    }

    public void Update(IUObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        var newCells = GetCoveredCells(gameObject);
        RemoveInternal(gameObject);

        foreach (var cell in newCells)
        {
            if (!_cells.TryGetValue(cell, out var set)) _cells.Add(cell, set = new(ReferenceEqualityComparer.Instance));
            set.Add(gameObject);
        }

        _objectCells[gameObject] = newCells;
    }

    public void Remove(IUObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        RemoveInternal(gameObject);
    }

    private void RemoveInternal(IUObject gameObject)
    {
        if (!_objectCells.Remove(gameObject, out var previousCells)) return;

        foreach (var cell in previousCells)
        {
            if (_cells.TryGetValue(cell, out var set) && set.Remove(gameObject) && set.Count == 0)
                _cells.Remove(cell);
        }
    }

    private GridPoint[] GetCoveredCells(IUObject gameObject)
    {
        var collidable = _collidableFactory(gameObject);
        Vector pos = collidable.Position, speed = collidable.Speed;
        if (pos.Length != 2 || speed.Length != 2) throw new ArgumentException("Position and speed vectors must be two-dimensional.", nameof(gameObject));

        var bounds = _boundsProvider(collidable.Shape, collidable.Angle);
        var (minX, minY, maxX, maxY) = bounds.SweptRange(pos, speed);

        if (_completedSegmentProvider?.Invoke(gameObject) is { } completed)
        {
            minX = Math.Min(minX, Math.Min(completed.Start[0], completed.End[0]) + bounds.MinX);
            maxX = Math.Max(maxX, Math.Max(completed.Start[0], completed.End[0]) + bounds.MaxX);
            minY = Math.Min(minY, Math.Min(completed.Start[1], completed.End[1]) + bounds.MinY);
            maxY = Math.Max(maxY, Math.Max(completed.Start[1], completed.End[1]) + bounds.MaxY);
        }

        int cellMinX = FloorDiv(minX, _cellSize);
        int cellMaxX = FloorDiv(maxX, _cellSize);
        int cellMinY = FloorDiv(minY, _cellSize);
        int cellMaxY = FloorDiv(maxY, _cellSize);

        return Enumerable.Range(cellMinX, cellMaxX - cellMinX + 1)
            .SelectMany(cx => Enumerable.Range(cellMinY, cellMaxY - cellMinY + 1).Select(cy => new GridPoint(cx, cy)))
            .ToArray();
    }

    private static int FloorDiv(int value, int divisor) =>
        (int)(value >= 0 ? value / divisor : ((long)value - divisor + 1) / divisor);
}
