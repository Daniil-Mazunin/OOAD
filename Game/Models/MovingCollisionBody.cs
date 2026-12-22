namespace Game;

public sealed class MovingCollisionBody : ICollisionBody
{
    private readonly IMovingObject _body;

    public MovingCollisionBody(IMovingObject body, string shape)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentException.ThrowIfNullOrWhiteSpace(shape);
        _body = body;
        Shape = shape;
    }

    public string Shape { get; }
    public CollisionVector Position => ToPlanar(_body.Position);
    public CollisionVector Velocity => ToPlanar(_body.Speed);

    private static CollisionVector ToPlanar(Vector vector)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(vector.Length, 2);
        return new(vector[0], vector[1]);
    }
}
