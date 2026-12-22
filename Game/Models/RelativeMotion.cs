namespace Game;

public readonly record struct RelativeMotion(CollisionVector Start, CollisionVector Velocity)
{
    public RelativeMotion Reverse() => new(-Start, -Velocity);

    public static RelativeMotion Between(
        CollisionStep source, CollisionVector targetEnd, CollisionVector targetVelocity)
    {
        var start = new CollisionVector(
            checked((long)((Int128)source.Start.X - targetEnd.X + targetVelocity.X)),
            checked((long)((Int128)source.Start.Y - targetEnd.Y + targetVelocity.Y)));
        var velocity = new CollisionVector(
            checked((long)((Int128)source.End.X - source.Start.X - targetVelocity.X)),
            checked((long)((Int128)source.End.Y - source.Start.Y - targetVelocity.Y)));
        return new(start, velocity);
    }
}
