namespace Game;

public sealed class Aabb : IEquatable<Aabb>
{
    public readonly record struct AxisBounds(int Min, int Max);

    public readonly record struct AxisBoundsPair(AxisBounds First, AxisBounds Second);

    public struct AxisEnumerator
    {
        private readonly Vector _min;
        private readonly Vector _max;
        private int _index;

        internal AxisEnumerator(Vector min, Vector max)
        {
            _min = min;
            _max = max;
            _index = -1;
        }

        public AxisBounds Current => new AxisBounds(_min[_index], _max[_index]);

        public bool MoveNext()
        {
            return ++_index < _min.Length;
        }
    }

    public struct PairAxisEnumerator
    {
        private readonly Vector _firstMin;
        private readonly Vector _firstMax;
        private readonly Vector _secondMin;
        private readonly Vector _secondMax;
        private int _index;

        internal PairAxisEnumerator(Aabb first, Aabb second)
        {
            _firstMin = first.Min;
            _firstMax = first.Max;
            _secondMin = second.Min;
            _secondMax = second.Max;
            _index = -1;
        }

        public AxisBoundsPair Current => new AxisBoundsPair(
            new AxisBounds(_firstMin[_index], _firstMax[_index]),
            new AxisBounds(_secondMin[_index], _secondMax[_index]));

        public bool MoveNext()
        {
            return ++_index < _firstMin.Length;
        }
    }

    public readonly struct AxisSequence
    {
        private readonly Vector _min;
        private readonly Vector _max;

        internal AxisSequence(Vector min, Vector max)
        {
            _min = min;
            _max = max;
        }

        public AxisEnumerator GetEnumerator()
        {
            return new AxisEnumerator(_min, _max);
        }
    }

    public readonly struct AxisPairSequence
    {
        private readonly Aabb _first;
        private readonly Aabb _second;

        internal AxisPairSequence(Aabb first, Aabb second)
        {
            _first = first;
            _second = second;
        }

        public PairAxisEnumerator GetEnumerator()
        {
            return new PairAxisEnumerator(_first, _second);
        }
    }

    public Vector Min { get; }
    public Vector Max { get; }

    public int Dimensions => Min.Length;

    public Aabb(Vector min, Vector max)
    {
        ArgumentNullException.ThrowIfNull(min);
        ArgumentNullException.ThrowIfNull(max);

        if (min.Length == 0 || min.Length != max.Length)
        {
            throw new ArgumentException("Aabb bounds must have the same non-zero length.");
        }

        foreach (var axis in new AxisSequence(min, max))
        {
            if (axis.Min > axis.Max)
            {
                throw new ArgumentException("Minimum bound must not exceed maximum bound on any axis.");
            }
        }

        Min = min;
        Max = max;
    }

    public AxisEnumerator GetEnumerator()
    {
        return new AxisEnumerator(Min, Max);
    }

    public AxisPairSequence ZipAxes(Aabb other)
    {
        ArgumentNullException.ThrowIfNull(other);
        EnsureSameLength(other);
        return new AxisPairSequence(this, other);
    }

    public long SideLengthSum
    {
        get
        {
            long sum = 0;
            foreach (var axis in this)
            {
                sum += (long)axis.Max - axis.Min;
            }

            return sum;
        }
    }

    public static Aabb FromCenterAndRadius(Vector center, int radius)
    {
        ArgumentNullException.ThrowIfNull(center);
        ArgumentOutOfRangeException.ThrowIfNegative(radius);

        if (center.Length == 0)
        {
            throw new ArgumentException("Center vector must have at least one dimension.", nameof(center));
        }

        var minCoords = new int[center.Length];
        var maxCoords = new int[center.Length];
        var index = 0;
        foreach (var coordinate in center)
        {
            minCoords[index] = ClampToInt((long)coordinate - radius);
            maxCoords[index] = ClampToInt((long)coordinate + radius);
            index++;
        }

        return new Aabb(new Vector(minCoords), new Vector(maxCoords));
    }

    public Aabb Fatten(int margin)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(margin);

        var minCoords = new int[Dimensions];
        var maxCoords = new int[Dimensions];
        var index = 0;
        foreach (var axis in this)
        {
            minCoords[index] = ClampToInt((long)axis.Min - margin);
            maxCoords[index] = ClampToInt((long)axis.Max + margin);
            index++;
        }

        return new Aabb(new Vector(minCoords), new Vector(maxCoords));
    }

    public bool Intersects(Aabb other)
    {
        foreach (var pair in ZipAxes(other))
        {
            if (pair.First.Max < pair.Second.Min || pair.First.Min > pair.Second.Max)
            {
                return false;
            }
        }

        return true;
    }

    public bool Contains(Aabb other)
    {
        foreach (var pair in ZipAxes(other))
        {
            if (pair.First.Min > pair.Second.Min || pair.First.Max < pair.Second.Max)
            {
                return false;
            }
        }

        return true;
    }

    public static Aabb Union(Aabb first, Aabb second)
    {
        ArgumentNullException.ThrowIfNull(first);
        var minCoords = new int[first.Dimensions];
        var maxCoords = new int[first.Dimensions];
        var index = 0;

        foreach (var pair in first.ZipAxes(second))
        {
            minCoords[index] = Math.Min(pair.First.Min, pair.Second.Min);
            maxCoords[index] = Math.Max(pair.First.Max, pair.Second.Max);
            index++;
        }

        return new Aabb(new Vector(minCoords), new Vector(maxCoords));
    }

    public static long UnionSideLengthSum(Aabb first, Aabb second)
    {
        ArgumentNullException.ThrowIfNull(first);
        long sum = 0;

        foreach (var pair in first.ZipAxes(second))
        {
            var min = Math.Min(pair.First.Min, pair.Second.Min);
            var max = Math.Max(pair.First.Max, pair.Second.Max);
            sum += (long)max - min;
        }

        return sum;
    }

    public bool Equals(Aabb? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Min.Equals(other.Min) && Max.Equals(other.Max);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Aabb);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Min, Max);
    }

    public static bool operator ==(Aabb? left, Aabb? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(Aabb? left, Aabb? right)
    {
        return !Equals(left, right);
    }

    private void EnsureSameLength(Aabb other)
    {
        if (Dimensions != other.Dimensions)
        {
            throw new ArgumentException("Aabb instances must have the same dimensionality.");
        }
    }

    private static int ClampToInt(long value)
    {
        return (int)Math.Clamp(value, int.MinValue, int.MaxValue);
    }
}
