using Xunit;

namespace Game.Tests;

public class AabbTests
{
    [Fact]
    public void FromCenterAndRadius_CreatesExpectedBounds()
    {
        var box = Aabb.FromCenterAndRadius(new Vector(new[] { 10, 20 }), 5);

        Assert.Equal(new Vector(new[] { 5, 15 }), box.Min);
        Assert.Equal(new Vector(new[] { 15, 25 }), box.Max);
        Assert.Equal(20L, box.SideLengthSum);
        Assert.Equal(2, box.Dimensions);
    }

    [Fact]
    public void Intersects_And_Contains_ReturnExpectedResults()
    {
        var outer = new Aabb(new Vector(new[] { 0, 0 }), new Vector(new[] { 20, 20 }));
        var inner = new Aabb(new Vector(new[] { 5, 5 }), new Vector(new[] { 10, 10 }));
        var overlapping = new Aabb(new Vector(new[] { 15, 15 }), new Vector(new[] { 25, 25 }));
        var disjoint = new Aabb(new Vector(new[] { 21, 0 }), new Vector(new[] { 30, 10 }));

        Assert.True(outer.Contains(inner));
        Assert.False(inner.Contains(outer));
        Assert.True(outer.Intersects(overlapping));
        Assert.False(outer.Intersects(disjoint));
    }

    [Fact]
    public void Fatten_Union_And_UnionSideLengthSum_ExpandBoundsCorrectly()
    {
        var box = new Aabb(new Vector(new[] { 0, 0 }), new Vector(new[] { 4, 4 }));
        var fattened = box.Fatten(3);

        Assert.Equal(new Vector(new[] { -3, -3 }), fattened.Min);
        Assert.Equal(new Vector(new[] { 7, 7 }), fattened.Max);

        var other = new Aabb(new Vector(new[] { -5, 2 }), new Vector(new[] { 2, 10 }));
        var union = Aabb.Union(box, other);

        Assert.Equal(new Vector(new[] { -5, 0 }), union.Min);
        Assert.Equal(new Vector(new[] { 4, 10 }), union.Max);
        Assert.Equal(union.SideLengthSum, Aabb.UnionSideLengthSum(box, other));
    }

    [Fact]
    public void AxisIterator_And_ValueEquality_BehaveAsExpected()
    {
        var first = new Aabb(new Vector(new[] { 1, 2 }), new Vector(new[] { 4, 6 }));
        var equal = new Aabb(new Vector(new[] { 1, 2 }), new Vector(new[] { 4, 6 }));
        var different = new Aabb(new Vector(new[] { 1, 2 }), new Vector(new[] { 5, 6 }));

        var axes = new List<Aabb.AxisBounds>();
        foreach (var axis in first)
        {
            axes.Add(axis);
        }

        Assert.Equal(new[] { new Aabb.AxisBounds(1, 4), new Aabb.AxisBounds(2, 6) }, axes);
        Assert.True(first == equal);
        Assert.True(first != different);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
    }

    [Fact]
    public void InvalidArguments_ThrowExpectedExceptions()
    {
        var valid = new Vector(new[] { 0, 0 });
        var validBox = new Aabb(valid, valid);
        var box3D = new Aabb(new Vector(new[] { 0, 0, 0 }), new Vector(new[] { 1, 1, 1 }));

        Assert.Throws<ArgumentNullException>(() => new Aabb(null!, valid));
        Assert.Throws<ArgumentNullException>(() => new Aabb(valid, null!));
        Assert.Throws<ArgumentException>(() => new Aabb(new Vector(Array.Empty<int>()), new Vector(Array.Empty<int>())));
        Assert.Throws<ArgumentException>(() => Aabb.FromCenterAndRadius(new Vector(Array.Empty<int>()), 1));
        Assert.Throws<ArgumentException>(() => new Aabb(new Vector(new[] { 5, 0 }), valid));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aabb.FromCenterAndRadius(valid, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => validBox.Fatten(-1));
        Assert.Throws<ArgumentNullException>(() => validBox.Intersects(null!));
        Assert.Throws<ArgumentNullException>(() => validBox.Contains(null!));
        Assert.Throws<ArgumentNullException>(() => Aabb.Union(null!, validBox));
        Assert.Throws<ArgumentNullException>(() => Aabb.UnionSideLengthSum(validBox, null!));
        Assert.Throws<ArgumentException>(() => validBox.Intersects(box3D));
    }
}
