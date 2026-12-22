namespace Game.Tests.Collisions;

public class CollisionStateStorageTests
{
    [Fact]
    public void RoundTripPreservesPairsSearchReachAndSpeedLimit()
    {
        var table = new CollisionStateTable(new(5));
        var mixed = new RelativeMotion(new(-3, 0), new(5, 0));
        var identical = new RelativeMotion(new(4, 0), default);
        table.RegisterShapes("Probe", "Disk", [default], [new(2, 0), new(-4, 2), new(7, 3), new(0, -6)]);
        CollisionVector[] shape = [default, identical.Start];
        table.RegisterShapes("Disk", "Disk", shape, shape);
        var expectedReach = table.SearchReach;
        using var buffer = new MemoryStream();

        CollisionStateStorage.Save(table, buffer);
        buffer.Position = 0;
        var restored = CollisionStateStorage.Load(buffer);
        var direct = restored.Intersects("Probe", "Disk", mixed);
        var reversed = restored.Intersects("Disk", "Probe", mixed.Reverse());
        var stationary = restored.Intersects("Probe", "Disk", new(new(0, -6), default));
        var miss = restored.Intersects("Probe", "Disk", default);
        var sameShape = restored.Intersects("Disk", "Disk", identical);
        var reversedSameShape = restored.Intersects("Disk", "Disk", identical.Reverse());
        var invalidSpeed = Record.Exception(
            () => restored.Intersects("Probe", "Disk", new(default, new(6, 0))));

        Assert.Equal(expectedReach, restored.SearchReach);
        Assert.True(direct);
        Assert.True(reversed);
        Assert.True(stationary);
        Assert.False(miss);
        Assert.True(sameShape);
        Assert.True(reversedSameShape);
        Assert.IsType<ArgumentOutOfRangeException>(invalidSpeed);
        Assert.Equal(buffer.Length, buffer.Position);
    }

    [Fact]
    public void LoadRejectsAnUnsupportedFormatVersion()
    {
        using var buffer = new MemoryStream([1, 0, 0, 0]);

        var error = Record.Exception(() => CollisionStateStorage.Load(buffer));

        Assert.IsType<ArgumentOutOfRangeException>(error);
    }

    [Fact]
    public void LoadRejectsTruncatedGeometry()
    {
        using var buffer = new MemoryStream();
        SavePointPair(buffer);
        buffer.SetLength(buffer.Length - 1);
        buffer.Position = 0;

        var error = Record.Exception(() => CollisionStateStorage.Load(buffer));

        Assert.IsType<EndOfStreamException>(error);
    }

    [Fact]
    public void LoadRejectsDuplicatePairRecords()
    {
        const int headerSize = 3 * sizeof(int);
        using var buffer = new MemoryStream();
        SavePointPair(buffer);
        var record = buffer.ToArray().AsSpan(headerSize);
        buffer.Write(record);
        buffer.Position = headerSize - sizeof(int);
        using var writer = new BinaryWriter(buffer);
        writer.Write(2);
        buffer.Position = 0;

        var error = Record.Exception(() => CollisionStateStorage.Load(buffer));

        Assert.IsType<ArgumentException>(error);
    }

    [Fact]
    public void LoadRejectsInvalidCoordinateSigns()
    {
        using var buffer = new MemoryStream();
        SavePointPair(buffer);
        buffer.Position = buffer.Length - 1;
        buffer.WriteByte(2);
        buffer.Position = 0;

        var error = Record.Exception(() => CollisionStateStorage.Load(buffer));

        Assert.IsType<ArgumentOutOfRangeException>(error);
    }

    [Fact]
    public void LoadRejectsNoncanonicalPairOrder()
    {
        const int headerSize = 3 * sizeof(int);
        const int nameLengthPrefixSize = 1;
        using var buffer = new MemoryStream();
        SavePointPair(buffer);
        buffer.Position = headerSize + nameLengthPrefixSize;
        buffer.WriteByte((byte)'Z');
        buffer.Position = 0;

        var error = Record.Exception(() => CollisionStateStorage.Load(buffer));

        Assert.IsType<ArgumentOutOfRangeException>(error);
    }

    [Fact]
    public void StoredSizeDependsOnUniqueDifferencesAtAnySpeedLimit()
    {
        var slow = new CollisionStateTable(new(0));
        slow.RegisterShapes("A", "B", [default], [new(-1, 0), default, new(1, 0)]);
        var fast = new CollisionStateTable(new(int.MaxValue));
        fast.RegisterShapes("A", "B", [default, new(1, 0)], [default, new(1, 0)]);
        using var slowStorage = new MemoryStream();
        using var fastStorage = new MemoryStream();
        var crossing = new RelativeMotion(new(-int.MaxValue, 0), new(int.MaxValue, 0));

        CollisionStateStorage.Save(slow, slowStorage);
        CollisionStateStorage.Save(fast, fastStorage);
        var contact = fast.Intersects("A", "B", crossing);

        Assert.Equal(slowStorage.Length, fastStorage.Length);
        Assert.Equal(2UL + 2UL * int.MaxValue, fast.SearchReach);
        Assert.True(contact);
    }

    [Fact]
    public void RoundTripPreservesWideDifferencesAndSaturatedReach()
    {
        var table = new CollisionStateTable(new(0));
        table.RegisterShapes("Zeta", "Alpha", [new(long.MinValue, 0)], [default, new(long.MaxValue, 0)]);
        var boundary = new RelativeMotion(new(long.MinValue, 0), default);
        var outside = new RelativeMotion(new(long.MinValue + 1, 0), default);
        using var buffer = new MemoryStream();

        CollisionStateStorage.Save(table, buffer);
        buffer.Position = 0;
        var restored = CollisionStateStorage.Load(buffer);
        var contact = restored.Intersects("Alpha", "Zeta", boundary);
        var miss = restored.Intersects("Alpha", "Zeta", outside);

        Assert.Equal(ulong.MaxValue, restored.SearchReach);
        Assert.True(contact);
        Assert.False(miss);
    }

    [Fact]
    public void EmptyTableRoundTripHasZeroReach()
    {
        using var buffer = new MemoryStream();
        CollisionStateStorage.Save(new(new(int.MaxValue)), buffer);
        buffer.Position = 0;

        var restored = CollisionStateStorage.Load(buffer);
        var contact = restored.Intersects("A", "B", default);

        Assert.Equal(0UL, restored.SearchReach);
        Assert.False(contact);
    }

    private static void SavePointPair(Stream buffer)
    {
        var table = new CollisionStateTable(new(0));
        table.RegisterShapes("A", "B", [default], [default]);
        CollisionStateStorage.Save(table, buffer);
    }
}
