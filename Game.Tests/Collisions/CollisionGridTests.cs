namespace Game.Tests.Collisions;

public class CollisionGridTests
{
    [Fact]
    public void CellSizeMustBePositive()
    {
        var error = Record.Exception(
            () => new CollisionGrid(0, ReferenceEqualityComparer.Instance));

        Assert.Equal("cellSize", Assert.IsType<ArgumentOutOfRangeException>(error).ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void QueryIncludesAdjacentCellsAcrossNegativeAndPositiveBoundaries(int extraOccupiedCells)
    {
        var grid = new CollisionGrid(10, ReferenceEqualityComparer.Instance);
        var left = new GameObject();
        var right = new GameObject();
        grid.Update(left, new(-11, -1));
        grid.Update(right, new(-10, 0));
        for (var index = 0; index <= extraOccupiedCells; index++)
            grid.Update(new GameObject(), new(index * 10, 0));

        var candidates = grid.At(new(-11, -1));

        Assert.True(candidates.SetEquals([left, right]));
    }

    [Theory]
    [InlineData(10UL, false)]
    [InlineData(11UL, true)]
    public void QueryRoundsReachUpToTheNextCell(ulong reach, bool expected)
    {
        var grid = new CollisionGrid(10, ReferenceEqualityComparer.Instance);
        var body = new GameObject();
        grid.Update(body, new(20, 0));

        var found = grid.At(new(9, 0), reach).Contains(body);

        Assert.Equal(expected, found);
    }

    [Fact]
    public void CandidateSnapshotPreservesMembershipAfterRemoval()
    {
        var grid = new CollisionGrid(10, ReferenceEqualityComparer.Instance);
        var body = new GameObject();
        grid.Update(body, default);

        var snapshot = grid.At(default);
        grid.Remove(body);
        var current = grid.At(default);

        Assert.Empty(current);
        Assert.Same(body, Assert.Single(snapshot));
    }

    [Fact]
    public void NullBodyCannotBeUpdatedOrRemoved()
    {
        var grid = new CollisionGrid(1, ReferenceEqualityComparer.Instance);

        var updateError = Record.Exception(() => grid.Update(null!, default));
        var removalError = Record.Exception(() => grid.Remove(null!));

        Assert.Equal("body", Assert.IsType<ArgumentNullException>(updateError).ParamName);
        Assert.Equal("body", Assert.IsType<ArgumentNullException>(removalError).ParamName);
    }

    [Fact]
    public void QuerySupportsReachLargerThanTheOffsetRange()
    {
        var grid = new CollisionGrid(1, ReferenceEqualityComparer.Instance);
        var body = new GameObject();
        grid.Update(body, new(long.MaxValue, 0));

        var candidates = grid.At(default, ulong.MaxValue);

        Assert.Same(body, Assert.Single(candidates));
    }

    [Fact]
    public void VersionChangesOnlyWhenCellMembershipChanges()
    {
        var grid = new CollisionGrid(10, ReferenceEqualityComparer.Instance);
        var body = new GameObject();
        var before = grid.Version;

        grid.Update(body, new(-10, 0));
        var added = grid.Version;
        grid.Update(body, new(-1, 9));
        var sameCell = grid.Version;
        grid.Update(body, new(-1, 10));
        var nextCell = grid.Version;
        grid.Remove(body);
        var removed = grid.Version;
        grid.Remove(body);
        var absent = grid.Version;

        Assert.Equal(before + 1, added);
        Assert.Equal(added, sameCell);
        Assert.Equal(sameCell + 1, nextCell);
        Assert.Equal(nextCell + 1, removed);
        Assert.Equal(removed, absent);
    }
}
