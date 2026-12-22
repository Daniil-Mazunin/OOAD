using System.Numerics;

namespace Game.Tests.Collisions;

public class CellCollisionTreeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ClassifiesContactAtEitherEndpoint(int startX)
    {
        var table = new CollisionStateTable(new(6));
        table.RegisterShapes("A", "B", [default], [default]);
        var motion = new RelativeMotion(new(startX, 0), new(1, 0));

        var contact = table.Intersects("A", "B", motion);

        Assert.True(contact);
    }

    [Fact]
    public void RingRetainsItsHoleAndAllOccupiedCells()
    {
        CollisionVector[] ring =
        [
            new(-1, -1), new(0, -1), new(1, -1), new(-1, 0),
            new(1, 0), new(-1, 1), new(0, 1), new(1, 1)
        ];
        var table = new CollisionStateTable(new(0));
        table.RegisterShapes("Probe", "Ring", [default], ring);
        var positions = from y in Enumerable.Range(-2, 5)
                        from x in Enumerable.Range(-2, 5)
                        select new CollisionVector(x, y);

        var hits = positions.Where(position => table.Intersects("Probe", "Ring", new(position, default))).ToArray();

        Assert.Equal(ring, hits);
    }

    [Theory]
    [InlineData(int.MaxValue, true)]
    [InlineData(int.MaxValue - 1, false)]
    public void DistinguishesCornerContactFromNearMissAtLongMaxValue(int dx, bool expected)
    {
        var table = new CollisionStateTable(new(int.MaxValue));
        table.RegisterShapes("A", "B", [default], [new(long.MaxValue, long.MaxValue)]);
        var motion = new RelativeMotion(new(long.MaxValue - 1, long.MaxValue), new(dx, int.MaxValue));

        var direct = table.Intersects("A", "B", motion);
        var reversed = table.Intersects("B", "A", motion.Reverse());

        Assert.Equal(expected, direct);
        Assert.Equal(expected, reversed);
    }

    [Fact]
    public void MatchesSeparatingAxisOracleForBothOrientations()
    {
        CollisionVector[] source = [default, new(1, -1), new(long.MinValue, long.MaxValue)];
        CollisionVector[] target =
        [
            default, new(-3, 4), new(long.MaxValue, long.MinValue), new(long.MaxValue, long.MaxValue)
        ];
        var table = new CollisionStateTable(new(int.MaxValue));
        table.RegisterShapes("A", "B", source, target);
        long[] starts = [long.MinValue, long.MinValue + 1, -4, 0, 4, long.MaxValue - 1, long.MaxValue];
        int[] speeds = [-int.MaxValue, -2, -1, 0, 1, 2, int.MaxValue];
        var cases = (from x in starts
                     from y in starts
                     from dx in speeds
                     from dy in speeds
                     let motion = new RelativeMotion(new(x, y), new(dx, dy))
                     select (Motion: motion,
                         Direct: source.Any(a => target.Any(b => OverlapsOnSeparatingAxes(motion, a, b))),
                         Reversed: target.Any(a => source.Any(b => OverlapsOnSeparatingAxes(motion, a, b))))).ToArray();

        var actual = cases.Select(item => (
            Direct: table.Intersects("A", "B", item.Motion),
            Reversed: table.Intersects("B", "A", item.Motion))).ToArray();

        Assert.Equal(cases.Select(item => (item.Direct, item.Reversed)), actual);
    }

    [Fact]
    public void DescendsThroughMultipleSplitsAndRejectsGapsWithinTheRoot()
    {
        var table = new CollisionStateTable(new(100));
        var cells = from x in Enumerable.Range(0, 8)
                    from y in Enumerable.Range(0, 8)
                    select new CollisionVector(4 * x, 6 * y);
        table.RegisterShapes("A", "B", [default], cells);
        RelativeMotion[] motions =
        [
            new(new(24, -5), new(0, 35)), new(new(-5, 42), new(33, 0)),
            new(new(22, -5), new(0, 60)), new(new(-5, 39), new(40, 0))
        ];

        var actual = motions.Select(motion => table.Intersects("A", "B", motion)).ToArray();

        Assert.Equal([true, true, false, false], actual);
    }

    private static bool OverlapsOnSeparatingAxes(RelativeMotion motion, CollisionVector a, CollisionVector b)
    {
        var x = 2 * ((BigInteger)motion.Start.X + a.X - b.X);
        var y = 2 * ((BigInteger)motion.Start.Y + a.Y - b.Y);
        var dx = 2 * (BigInteger)motion.Velocity.X;
        var dy = 2 * (BigInteger)motion.Velocity.Y;
        return BigInteger.Min(x, x + dx) <= 1 && BigInteger.Max(x, x + dx) >= -1
            && BigInteger.Min(y, y + dy) <= 1 && BigInteger.Max(y, y + dy) >= -1
            && BigInteger.Abs(x * dy - y * dx) <= BigInteger.Abs(dx) + BigInteger.Abs(dy);
    }
}
