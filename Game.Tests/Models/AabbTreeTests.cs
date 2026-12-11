using Moq;
using Xunit;

namespace Game.Tests;

public class AabbTreeTests
{
    private static IUObject CreateObjectMock()
    {
        return new Mock<IUObject>().Object;
    }

    [Fact]
    public void FindIntersectingObjects_EmptyTree_ReturnsEmpty()
    {
        var tree = new AabbTree();
        var results = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 10));

        Assert.Empty(results);
        Assert.Equal(0, tree.Count);
    }

    [Fact]
    public void UpdateObjectBounds_ManySequentialObjects_FindsExactOverlappingCandidates()
    {
        var tree = new AabbTree();
        var objects = Enumerable.Range(0, 200)
            .Select(_ => CreateObjectMock())
            .ToArray();

        foreach (var pair in objects.Select((obj, index) => (obj, index)))
        {
            tree.UpdateObjectBounds(pair.obj, Aabb.FromCenterAndRadius(new Vector(new[] { pair.index * 20, 0 }), 5));
        }

        Assert.Equal(200, tree.Count);

        var hits = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 1000, 0 }), 10));
        Assert.Single(hits);
        Assert.Same(objects[50], hits[0]);
    }

    [Fact]
    public void UpdateObjectBounds_WithFatMargin_SkipsTreeReinsertionInsideMargin()
    {
        var tree = new AabbTree(fatMargin: 10);
        var obj = CreateObjectMock();

        Assert.True(tree.UpdateObjectBounds(obj, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5)));
        Assert.False(tree.UpdateObjectBounds(obj, Aabb.FromCenterAndRadius(new Vector(new[] { 8, 0 }), 5)));
        Assert.True(tree.UpdateObjectBounds(obj, Aabb.FromCenterAndRadius(new Vector(new[] { 15, 0 }), 5)));

        var hitsAtNewPosition = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 15, 0 }), 2));
        Assert.Single(hitsAtNewPosition);
        Assert.Same(obj, hitsAtNewPosition[0]);
    }

    [Fact]
    public void UpdateObjectBounds_WhenObjectShrinksSignificantly_TightensStoredBounds()
    {
        var tree = new AabbTree(fatMargin: 10);
        var obj = CreateObjectMock();

        Assert.True(tree.UpdateObjectBounds(obj, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 500)));
        Assert.True(tree.UpdateObjectBounds(obj, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 1)));

        var farHits = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 300, 0 }), 5));
        Assert.Empty(farHits);

        var nearHits = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 1));
        Assert.Single(nearHits);
        Assert.Same(obj, nearHits[0]);
    }

    [Fact]
    public void UpdateObjectBounds_HeterogeneousSizes_FindsSmallAndLargeOverlaps()
    {
        var tree = new AabbTree();
        var station = CreateObjectMock();
        var projectile = CreateObjectMock();

        tree.UpdateObjectBounds(station, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 500));
        tree.UpdateObjectBounds(projectile, Aabb.FromCenterAndRadius(new Vector(new[] { 490, 0 }), 1));

        var hits = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 490, 0 }), 1));
        Assert.Equal(2, hits.Count);
        Assert.Contains(station, hits);
        Assert.Contains(projectile, hits);
    }

    [Fact]
    public void RemoveObject_ExistingAndMissingObjects_BehavesCorrectly()
    {
        var tree = new AabbTree();
        var first = CreateObjectMock();
        var second = CreateObjectMock();

        tree.UpdateObjectBounds(first, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5));
        tree.UpdateObjectBounds(second, Aabb.FromCenterAndRadius(new Vector(new[] { 2, 0 }), 5));

        Assert.True(tree.ContainsObject(first));
        Assert.True(tree.RemoveObject(first));
        Assert.False(tree.ContainsObject(first));
        Assert.False(tree.RemoveObject(first));
        Assert.Equal(1, tree.Count);

        var hits = tree.FindIntersectingObjects(Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 10));
        Assert.Single(hits);
        Assert.Same(second, hits[0]);
    }

    [Fact]
    public void UpdateObjectBounds_DimensionalityMismatch_PreservesConsistentTreeState()
    {
        var tree = new AabbTree();
        var obj = CreateObjectMock();
        var bounds2D = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5);
        var bounds3D = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0, 0 }), 5);

        tree.UpdateObjectBounds(obj, bounds2D);

        Assert.Throws<ArgumentException>(() => tree.UpdateObjectBounds(obj, bounds3D));
        Assert.Throws<ArgumentException>(() => tree.UpdateObjectBounds(CreateObjectMock(), bounds3D));
        Assert.Throws<ArgumentException>(() => tree.FindIntersectingObjects(bounds3D));

        Assert.Equal(1, tree.Count);
        Assert.True(tree.ContainsObject(obj));
        Assert.Single(tree.FindIntersectingObjects(bounds2D));
        Assert.True(tree.RemoveObject(obj));
        Assert.Equal(0, tree.Count);

        tree.UpdateObjectBounds(obj, bounds3D);
        Assert.Single(tree.FindIntersectingObjects(bounds3D));
    }

    [Fact]
    public void UpdateObjectBounds_UsesReferenceEqualityByDefaultEvenWhenEqualsIsOverridden()
    {
        var tree = new AabbTree();
        var first = new ValueEqualGameObject(1);
        var second = new ValueEqualGameObject(1);

        tree.UpdateObjectBounds(first, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 5));
        tree.UpdateObjectBounds(second, Aabb.FromCenterAndRadius(new Vector(new[] { 2, 0 }), 5));

        Assert.Equal(2, tree.Count);
        Assert.True(tree.RemoveObject(first));
        Assert.Equal(1, tree.Count);
        Assert.True(tree.ContainsObject(second));
        Assert.True(tree.RemoveObject(second));
        Assert.Equal(0, tree.Count);
    }

    [Fact]
    public void UpdateAndRemoveObject_CoverLeftRightBranchesRotationsAndIdenticalBounds()
    {
        var tree = new AabbTree();
        var identicalBounds = Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 50);
        var dup1 = CreateObjectMock();
        var dup2 = CreateObjectMock();
        var farLeft = CreateObjectMock();
        var farRight = CreateObjectMock();

        tree.UpdateObjectBounds(dup1, identicalBounds);
        tree.UpdateObjectBounds(dup2, identicalBounds);
        tree.UpdateObjectBounds(farLeft, Aabb.FromCenterAndRadius(new Vector(new[] { -1000, 0 }), 5));
        tree.UpdateObjectBounds(farRight, Aabb.FromCenterAndRadius(new Vector(new[] { 1000, 0 }), 5));

        foreach (var i in Enumerable.Range(1, 30))
        {
            tree.UpdateObjectBounds(CreateObjectMock(), Aabb.FromCenterAndRadius(new Vector(new[] { -i * 30, 0 }), 5));
            tree.UpdateObjectBounds(CreateObjectMock(), Aabb.FromCenterAndRadius(new Vector(new[] { i * 30, 0 }), 5));
        }

        Assert.True(tree.RemoveObject(dup2));
        Assert.True(tree.RemoveObject(dup1));
        Assert.True(tree.RemoveObject(farRight));
        Assert.True(tree.RemoveObject(farLeft));

        var small = CreateObjectMock();
        var wideLeft1 = CreateObjectMock();
        var wideLeft2 = CreateObjectMock();
        var wideRight = CreateObjectMock();
        var tree2 = new AabbTree();
        tree2.UpdateObjectBounds(wideLeft1, Aabb.FromCenterAndRadius(new Vector(new[] { 0, 0 }), 80));
        tree2.UpdateObjectBounds(wideLeft2, Aabb.FromCenterAndRadius(new Vector(new[] { -5, 0 }), 80));
        tree2.UpdateObjectBounds(wideRight, Aabb.FromCenterAndRadius(new Vector(new[] { 60, 0 }), 50));
        tree2.UpdateObjectBounds(small, Aabb.FromCenterAndRadius(new Vector(new[] { 55, 0 }), 5));
        Assert.True(tree2.RemoveObject(small));
        Assert.True(tree2.RemoveObject(wideLeft1));
        Assert.True(tree2.RemoveObject(wideLeft2));
        Assert.True(tree2.RemoveObject(wideRight));

        Assert.Throws<ArgumentNullException>(() => tree.UpdateObjectBounds(CreateObjectMock(), null!));
        Assert.Throws<ArgumentNullException>(() => tree.FindIntersectingObjects(null!));
    }

    private sealed class ValueEqualGameObject(int id) : IUObject
    {
        public int Id { get; } = id;

        public object this[string key]
        {
            get => throw new KeyNotFoundException(key);
            set => throw new NotSupportedException();
        }

        public bool TryGetValue(string key, out object? value)
        {
            value = null;
            return false;
        }

        public override bool Equals(object? obj)
        {
            return obj is ValueEqualGameObject other && Id == other.Id;
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }
    }
}
