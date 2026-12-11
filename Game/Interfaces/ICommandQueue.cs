using System.Diagnostics.CodeAnalysis;

namespace Game;

public interface ICommandQueue
{
    void Enqueue(ICommand command);
    bool TryDequeue([NotNullWhen(true)] out ICommand? command);
}
