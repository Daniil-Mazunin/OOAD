using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Game;

public class CommandQueue : ICommandQueue, IMessageReceiver
{
    private readonly ConcurrentQueue<ICommand> _queue = new();
    private readonly int _capacity;

    public CommandQueue(int capacity = int.MaxValue)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        _capacity = capacity;
    }

    public bool CanAccept(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _queue.Count < _capacity;
    }

    public void Receive(ICommand cmd)
    {
        Enqueue(cmd);
    }

    public void Enqueue(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (_queue.Count >= _capacity)
        {
            throw new InvalidOperationException("Command queue capacity exceeded.");
        }

        _queue.Enqueue(command);
    }

    public bool TryDequeue([NotNullWhen(true)] out ICommand? command)
    {
        return _queue.TryDequeue(out command);
    }
}
