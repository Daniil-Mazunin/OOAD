namespace Game;

public interface IExceptionHandlerRegistry
{
    void Register(Type commandType, Type exceptionType, IExceptionHandler handler);
    IExceptionHandler Resolve(ICommand command, Exception exception);
}
