namespace Game;

public class LazyCollisionClassifier : ICollisionClassifier
{
    private readonly Lazy<CollisionTreeClassifier> _classifier;

    public LazyCollisionClassifier(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _classifier = new Lazy<CollisionTreeClassifier>(
            () => CollisionTreeClassifier.Load(filePath),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public LazyCollisionClassifier(Func<CollisionTreeClassifier> loader)
    {
        ArgumentNullException.ThrowIfNull(loader);
        _classifier = new Lazy<CollisionTreeClassifier>(
            loader,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public bool IsLoaded => _classifier.IsValueCreated;

    public bool HasCollision(ICollidable first, ICollidable second)
    {
        return _classifier.Value.HasCollision(first, second);
    }

    public DiscreteBounds GetBounds(string shapeId, Angle angle)
    {
        return _classifier.Value.GetBounds(shapeId, angle);
    }
}
