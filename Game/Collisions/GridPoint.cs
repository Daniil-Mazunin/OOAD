namespace Game;

public readonly record struct GridPoint(int X, int Y);

public readonly record struct DiscreteBounds(int MinX, int MinY, int MaxX, int MaxY)
{
    public bool OverlapsSwept(DiscreteBounds other, int dx, int dy, int dvx, int dvy)
    {
        return !(dx < MinX - other.MaxX - Math.Max(0, dvx)
            || dx > MaxX - other.MinX - Math.Min(0, dvx)
            || dy < MinY - other.MaxY - Math.Max(0, dvy)
            || dy > MaxY - other.MinY - Math.Min(0, dvy));
    }

    public (int MinX, int MinY, int MaxX, int MaxY) SweptRange(Vector position, Vector speed)
    {
        return (
            position[0] + MinX + Math.Min(0, speed[0]),
            position[1] + MinY + Math.Min(0, speed[1]),
            position[0] + MaxX + Math.Max(0, speed[0]),
            position[1] + MaxY + Math.Max(0, speed[1]));
    }

    public double ContactTime(DiscreteBounds other, int dx, int dy, int dvx, int dvy)
    {
        double tx = AxisEntry(dx, dvx, MinX - other.MaxX - 1.0, MaxX - other.MinX + 1.0);
        double ty = AxisEntry(dy, dvy, MinY - other.MaxY - 1.0, MaxY - other.MinY + 1.0);
        return Math.Max(0.0, Math.Max(tx, ty));
    }

    private static double AxisEntry(int offset, int velocity, double min, double max) =>
        velocity == 0 ? 0.0 : Math.Min((min - offset) / velocity, (max - offset) / velocity);
}
