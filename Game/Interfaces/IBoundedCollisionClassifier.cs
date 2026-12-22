namespace Game;

public interface IBoundedCollisionClassifier : ICollisionClassifier
{
    ulong SearchReach { get; }
}
