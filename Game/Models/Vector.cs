namespace Game;

public class Vector
{
    public int[] Coordinates { get; }

    public int Length => Coordinates.Length;

    public int this[int index] => Coordinates[index];

    public struct CoordinateEnumerator
    {
        private readonly int[] _coordinates;
        private int _index;

        internal CoordinateEnumerator(int[] coordinates)
        {
            _coordinates = coordinates;
            _index = -1;
        }

        public int Current => _coordinates[_index];

        public bool MoveNext()
        {
            return ++_index < _coordinates.Length;
        }
    }

    public CoordinateEnumerator GetEnumerator()
    {
        return new CoordinateEnumerator(Coordinates);
    }

    public readonly record struct CoordinatePair(int First, int Second);

    public struct PairCoordinateEnumerator
    {
        private readonly int[] _first;
        private readonly int[] _second;
        private int _index;

        internal PairCoordinateEnumerator(int[] first, int[] second)
        {
            _first = first;
            _second = second;
            _index = -1;
        }

        public CoordinatePair Current => new CoordinatePair(_first[_index], _second[_index]);

        public bool MoveNext()
        {
            return ++_index < _first.Length;
        }
    }

    public readonly struct CoordinatePairSequence
    {
        private readonly int[] _first;
        private readonly int[] _second;

        internal CoordinatePairSequence(int[] first, int[] second)
        {
            _first = first;
            _second = second;
        }

        public PairCoordinateEnumerator GetEnumerator()
        {
            return new PairCoordinateEnumerator(_first, _second);
        }
    }

    public CoordinatePairSequence ZipCoordinates(Vector other)
    {
        EnsureSameLength(this, other);
        return new CoordinatePairSequence(Coordinates, other.Coordinates);
    }

    public Vector(int[] Coordinates)
    {
        ArgumentNullException.ThrowIfNull(Coordinates);
        this.Coordinates = Coordinates.ToArray();
    }

    private static void EnsureSameLength(Vector a, Vector b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Coordinates.Length != b.Coordinates.Length)
        {
            throw new ArgumentException("Vectors must be of the same length.");
        }
    }

    public static Vector operator +(Vector a, Vector b)
    {
        EnsureSameLength(a, b);
        return new Vector(a.Coordinates.Zip(b.Coordinates, (x, y) => x + y).ToArray());
    }

    public static Vector operator -(Vector a, Vector b)
    {
        EnsureSameLength(a, b);
        return new Vector(a.Coordinates.Zip(b.Coordinates, (x, y) => x - y).ToArray());
    }

    public static Vector operator *(int scalar, Vector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);
        return new Vector(vector.Coordinates.Select(x => scalar * x).ToArray());
    }

    public static Vector operator *(Vector vector, int scalar)
    {
        return scalar * vector;
    }

    public static bool operator ==(Vector? a, Vector? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return a.Coordinates.SequenceEqual(b.Coordinates);
    }

    public static bool operator !=(Vector? a, Vector? b)
    {
        return !(a == b);
    }

    public override bool Equals(object? obj)
    {
        if (obj is Vector other)
        {
            return Coordinates.SequenceEqual(other.Coordinates);
        }
        return false;
    }

    public override int GetHashCode()
    {
        return Coordinates.Aggregate(17, (current, item) => current * 31 + item);
    }
}
