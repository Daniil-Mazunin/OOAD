using Xunit;

namespace Game.Tests;

public class SpatialNeighborhoodGridTests
{
    private sealed class TestCollidableAdapter(IUObject gameObject) : ICollidable
    {
        public Vector Position => (Vector)gameObject["Position"];
        public Vector Speed => (Vector)gameObject["Speed"];
        public string Shape => (string)gameObject["Shape"];
        public Angle Angle => (Angle)gameObject["Angle"];
    }

    private static SpatialNeighborhoodGrid CreateGrid(int cellSize = 10)
    {
        var shapeBounds = new DiscreteBounds(-1, -1, 1, 1);
        return new SpatialNeighborhoodGrid(
            cellSize,
            obj => new TestCollidableAdapter(obj),
            (_, _) => shapeBounds);
    }

    private static GameObject CreateObject(int x, int y, int vx = 0, int vy = 0, string shape = "Ship")
    {
        return new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { x, y }),
            ["Speed"] = new Vector(new[] { vx, vy }),
            ["Shape"] = shape,
            ["Angle"] = new Angle(0)
        });
    }

    [Fact]
    public void Constructor_InvalidArguments_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SpatialNeighborhoodGrid(0, obj => new TestCollidableAdapter(obj), (_, _) => new DiscreteBounds(0, 0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() =>
            new SpatialNeighborhoodGrid(10, null!, (_, _) => new DiscreteBounds(0, 0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() =>
            new SpatialNeighborhoodGrid(10, obj => new TestCollidableAdapter(obj), null!));
    }

    [Fact]
    public void GetCandidates_HandlesNegativeCoordinatesAndExcludesSelf()
    {
        var grid = CreateGrid(cellSize: 10);
        var shipA = CreateObject(-5, -5);
        var shipB = CreateObject(-2, -2);
        var shipFar = CreateObject(-25, -25);

        grid.Update(shipA);
        grid.Update(shipB);
        grid.Update(shipFar);

        var candidates = grid.GetCandidates(shipA);

        Assert.Single(candidates);
        Assert.Contains(shipB, candidates);
        Assert.DoesNotContain(shipA, candidates);
        Assert.DoesNotContain(shipFar, candidates);
    }

    [Fact]
    public void GetCandidates_SweptVelocityFindsFastObjectAcrossCells()
    {
        var grid = CreateGrid(cellSize: 10);
        var torpedo = CreateObject(0, 5, vx: 25, vy: 0, shape: "Torpedo");
        var target = CreateObject(15, 5);

        grid.Update(torpedo);
        grid.Update(target);

        var candidates = grid.GetCandidates(torpedo);

        Assert.Contains(target, candidates);
    }

    [Fact]
    public void UpdateAndRemove_MovesAndCleansObjectFromOldCells()
    {
        var grid = CreateGrid(cellSize: 10);
        var ship = CreateObject(2, 2);
        var stationary = CreateObject(3, 3);

        grid.Update(ship);
        grid.Update(stationary);
        Assert.Contains(ship, grid.GetCandidates(stationary));

        ship["Position"] = new Vector(new[] { 50, 50 });
        grid.Update(ship);
        Assert.DoesNotContain(ship, grid.GetCandidates(stationary));

        grid.Remove(ship);
        grid.Remove(ship);
        Assert.Empty(grid.GetCandidates(ship));
    }

    [Fact]
    public void GridOperations_InvalidObjects_ThrowExpectedExceptions()
    {
        var grid = CreateGrid(10);
        Assert.Throws<ArgumentNullException>(() => grid.Update(null!));
        Assert.Throws<ArgumentNullException>(() => grid.Remove(null!));
        Assert.Throws<ArgumentNullException>(() => grid.GetCandidates(null!));

        var badObject = new GameObject(new Dictionary<string, object>
        {
            ["Position"] = new Vector(new[] { 1, 2, 3 }),
            ["Speed"] = new Vector(new[] { 0, 0 }),
            ["Shape"] = "Ship"
        });
        Assert.Throws<ArgumentException>(() => grid.Update(badObject));
    }

    [Fact]
    public void GetCandidates_WithHundredsOfObjects_ReturnsOnlyLocalNeighborhood()
    {
        var grid = CreateGrid(cellSize: 16);
        var objects = new List<GameObject>();

        for (var i = 0; i < 600; i++)
        {
            var obj = CreateObject((i % 30) * 20, (i / 30) * 20);
            objects.Add(obj);
            grid.Update(obj);
        }

        var probe = CreateObject(1, 1);
        var candidates = grid.GetCandidates(probe);

        Assert.True(candidates.Count <= 4);
        Assert.Contains(objects[0], candidates);
    }

    [Fact]
    public void Update_WithCompletedSegmentProvider_RetainsPreviousTickNeighborhood()
    {
        var shapeBounds = new DiscreteBounds(0, 0, 0, 0);
        var frame = new CollisionFrame();
        var grid = new SpatialNeighborhoodGrid(
            10,
            obj => new TestCollidableAdapter(obj),
            (_, _) => shapeBounds,
            obj => frame.TryGetCompletedSegment(obj, out var seg) ? seg : null);

        var ship = CreateObject(25, 0, vx: 5, vy: 0);
        frame.BeginObjectStep(ship, new Vector(new[] { 5, 0 }));
        frame.CompleteObjectStep(ship, new Vector(new[] { 25, 0 }), new Vector(new[] { 20, 0 }));
        grid.Update(ship);

        var probeInPreviousCell = CreateObject(6, 0);
        Assert.Contains(ship, grid.GetCandidates(probeInPreviousCell));
    }
}
