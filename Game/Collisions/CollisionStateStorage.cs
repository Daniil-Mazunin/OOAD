using System.Text;

namespace Game;

public static class CollisionStateStorage
{
    private const int FormatVersion = 2;

    public static void Save(CollisionStateTable table, Stream destination)
    {
        ArgumentNullException.ThrowIfNull(table);
        using var writer = new BinaryWriter(destination, Encoding.UTF8, leaveOpen: true);
        var pairs = table.CapturePrepared().Pairs
            .Where(entry => string.CompareOrdinal(entry.Key.First, entry.Key.Second) <= 0)
            .ToList();

        writer.Write(FormatVersion);
        writer.Write(table.MaximumSpeed);
        writer.Write(pairs.Count);
        pairs.ForEach(entry => WritePair(writer, entry.Key, entry.Value));
    }

    public static CollisionStateTable Load(Stream source)
    {
        using var reader = new BinaryReader(source, Encoding.UTF8, leaveOpen: true);
        var version = reader.ReadInt32();
        ArgumentOutOfRangeException.ThrowIfNotEqual(version, FormatVersion);
        var table = new CollisionStateTable(new(reader.ReadInt32()));
        var pairs = Enumerable.Range(0, reader.ReadInt32()).Select(_ => ReadPair(reader))
            .ToDictionary(entry => entry.Pair, entry => entry.Tree);
        table.RegisterTrees(pairs.Select(entry => (entry.Key, entry.Value)));
        return table;
    }

    private static void WritePair(BinaryWriter writer, ShapePair pair, OrientedCollisionTree geometry)
    {
        writer.Write(pair.First);
        writer.Write(pair.Second);
        writer.Write(geometry.CellCount);
        geometry.VisitCells(cell =>
        {
            WriteCoordinate(writer, cell.X);
            WriteCoordinate(writer, cell.Y);
        });
    }

    private static (ShapePair Pair, CellCollisionTree Tree) ReadPair(BinaryReader reader)
    {
        var pair = new ShapePair(reader.ReadString(), reader.ReadString());
        ArgumentOutOfRangeException.ThrowIfGreaterThan(string.CompareOrdinal(pair.First, pair.Second), 0);
        var cells = Enumerable.Range(0, reader.ReadInt32())
            .Select(_ => new MinkowskiCell(ReadCoordinate(reader), ReadCoordinate(reader)));
        return (pair, new(cells));
    }

    private static void WriteCoordinate(BinaryWriter writer, Int128 coordinate)
    {
        writer.Write((ulong)Int128.Abs(coordinate));
        writer.Write(coordinate < 0);
    }

    private static Int128 ReadCoordinate(BinaryReader reader)
    {
        var magnitude = (Int128)reader.ReadUInt64();
        var negative = reader.ReadByte();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(negative, (byte)1);
        return magnitude * (1 - 2 * negative);
    }
}
