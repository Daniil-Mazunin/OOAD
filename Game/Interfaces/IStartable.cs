namespace Game;

public interface IStartable
{
    IUObject GameObject { get; }
    string CommandName { get; }
    IReadOnlyDictionary<string, object> Parameters { get; }
}
