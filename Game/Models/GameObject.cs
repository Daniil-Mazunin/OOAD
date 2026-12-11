namespace Game;

public class GameObject : IUObject
{
    private readonly IDictionary<string, object> _properties;

    public GameObject() : this(new Dictionary<string, object>())
    {
    }

    public GameObject(IDictionary<string, object> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        _properties = properties;
    }

    public object this[string key]
    {
        get
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            if (!_properties.TryGetValue(key, out var value))
            {
                throw new KeyNotFoundException($"Property '{key}' not found");
            }

            return value;
        }
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(value);
            _properties[key] = value;
        }
    }

    public bool TryGetValue(string key, out object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _properties.TryGetValue(key, out value);
    }
}
