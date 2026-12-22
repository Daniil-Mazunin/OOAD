namespace Game;

public readonly record struct CollisionVector(long X, long Y)
{
    public static CollisionVector operator -(CollisionVector left, CollisionVector right) =>
        new(checked(left.X - right.X), checked(left.Y - right.Y));

    public static CollisionVector operator -(CollisionVector value) =>
        new(checked(-value.X), checked(-value.Y));
}
