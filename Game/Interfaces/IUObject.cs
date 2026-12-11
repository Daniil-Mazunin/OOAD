namespace Game;

public interface IUObject
{
    object this[string key] { get; set; }
    bool TryGetValue(string key, out object? value);
}
