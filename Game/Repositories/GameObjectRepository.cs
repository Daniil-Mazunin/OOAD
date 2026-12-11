using System.Collections.Concurrent;

namespace Game;

public class GameObjectRepository : IGameObjectRepository
{
    private readonly ConcurrentDictionary<string, IUObject> _objects = new();

    public IUObject Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!_objects.TryGetValue(id, out var gameObject))
        {
            throw new KeyNotFoundException($"Game object with id '{id}' not found");
        }

        return gameObject;
    }

    public void Add(string id, IUObject gameObject)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(gameObject);
        if (!_objects.TryAdd(id, gameObject))
        {
            throw new InvalidOperationException($"Game object with id '{id}' already exists");
        }
    }
}
