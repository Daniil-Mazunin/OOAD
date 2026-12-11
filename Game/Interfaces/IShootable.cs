namespace Game;

public interface IShootable
{
    string ProjectileType { get; }
    Vector Position { get; }
    Vector ProjectileVelocity { get; }
}
