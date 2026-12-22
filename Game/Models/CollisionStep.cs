namespace Game;

public readonly record struct CollisionStep(CollisionVector Start, CollisionVector End)
{
    public CollisionVector Displacement => End - Start;
}
