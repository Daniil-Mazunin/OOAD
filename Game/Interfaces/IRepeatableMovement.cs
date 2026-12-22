namespace Game;

public interface IRepeatableMovement : ICommand
{
    bool CanMove();
}
