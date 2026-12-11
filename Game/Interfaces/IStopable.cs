namespace Game;

public interface IStopable
{
    IUObject GameObject { get; }
    string CommandName { get; }
}
