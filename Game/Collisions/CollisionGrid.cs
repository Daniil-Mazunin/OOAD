using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace Game;

public sealed class CollisionGrid : ICollisionCandidates
{
    private readonly Lock _gate = new();
    private readonly ConditionalWeakTable<IUObject, object> _movementLifetimes = new();
    private readonly Dictionary<IUObject, GridCell> _locations;
    private readonly Dictionary<GridCell, ImmutableHashSet<IUObject>> _cells = new();
    private readonly ImmutableHashSet<IUObject> _empty;
    private readonly int _cellSize;
    private long _version;

    public CollisionGrid(int cellSize, IEqualityComparer<IUObject> identity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);
        ArgumentNullException.ThrowIfNull(identity);
        _cellSize = cellSize;
        _empty = ImmutableHashSet.Create<IUObject>(identity);
        _locations = new(identity);
    }

    public long Version => Interlocked.Read(ref _version);
    public object GetMovementLifetime(IUObject body) => _movementLifetimes.GetOrCreateValue(body);

    public bool IsActive(IUObject body)
    {
        lock (_gate) return _locations.ContainsKey(body);
    }

    public void Update(IUObject body, CollisionVector position)
    {
        ArgumentNullException.ThrowIfNull(body);
        var next = GridCell.Containing(position, _cellSize);
        using var scope = _gate.EnterScope();
        var previous = _locations.GetValueOrDefault(body, next);
        var added = !_locations.ContainsKey(body);
        _ = previous != next && RemoveFromCell(body, previous);
        _cells[next] = _cells.GetValueOrDefault(next, _empty).Add(body);
        _locations[body] = next;
        Interlocked.Add(ref _version, Convert.ToInt64(added || previous != next));
    }

    public void Remove(IUObject body)
    {
        ArgumentNullException.ThrowIfNull(body);
        using var scope = _gate.EnterScope();
        var previous = _locations.GetValueOrDefault(body);
        var removed = _locations.Remove(body);
        _ = removed && RemoveFromCell(body, previous);
        _movementLifetimes.Remove(body);
        Interlocked.Add(ref _version, Convert.ToInt64(removed));
    }

    public ImmutableHashSet<IUObject> At(CollisionVector position, ulong reach = 0)
    {
        lock (_gate)
            return GridCell.Neighborhood(GridCell.Containing(position, _cellSize), _cellSize, reach, _cells.Keys)
                .Aggregate(_empty, (snapshot, cell) => snapshot.Union(_cells.GetValueOrDefault(cell, _empty)));
    }

    private bool RemoveFromCell(IUObject body, GridCell cell)
    {
        var occupants = _cells[cell].Remove(body);
        _cells[cell] = occupants;
        return !occupants.IsEmpty || _cells.Remove(cell);
    }
}
