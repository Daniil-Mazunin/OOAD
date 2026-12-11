namespace Game;

public class SetPropertyCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly string _key;
    private readonly object _value;

    public SetPropertyCommand(IUObject gameObject, string key, object value)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        _gameObject = gameObject;
        _key = key;
        _value = value;
    }

    public void Execute()
    {
        _gameObject[_key] = _value;
    }
}
