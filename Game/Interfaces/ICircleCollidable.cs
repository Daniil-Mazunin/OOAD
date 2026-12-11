namespace Game;

public interface ICircleCollidable : ICollidable
{
    Vector Position { get; }
    int Radius { get; }
}
