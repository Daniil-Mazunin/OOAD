namespace Game;

public interface ICollisionClassifier
{
    bool Intersects(string firstShape, string secondShape, RelativeMotion motion);
}
