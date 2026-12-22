namespace Game;

public interface ICollisionBody
{
    string Shape { get; }
    CollisionVector Position { get; }
    CollisionVector Velocity { get; }
}
