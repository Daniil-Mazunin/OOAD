namespace Game;

public interface IExceptionHandler
{
    void Handle(ICommand command, Exception exception);
}
