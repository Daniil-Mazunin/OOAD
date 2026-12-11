namespace Game;

public class Vector
{
    public int[] Coordinates { get; }

    public int Length => Coordinates.Length;

    public int this[int index] => Coordinates[index];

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
