namespace Game;

public interface ICollidable
{
    Vector Position { get; }
    Vector Speed { get; }
    string Shape { get; }
    Angle Angle { get; }
}
