namespace Game;

public interface ICollisionClassifier
{
    bool HasCollision(ICollidable first, ICollidable second);
    DiscreteBounds GetBounds(string shapeId, Angle angle);
}
