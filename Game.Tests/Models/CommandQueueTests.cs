using Moq;
using Xunit;

namespace Game.Tests;

public class CommandQueueTests
{
    [Fact]
    public void EnqueueAndTryDequeue_PreservesFifoOrder()
    {
        var queue = new CommandQueue();
        var cmd1 = new Mock<ICommand>().Object;
        var cmd2 = new Mock<ICommand>().Object;

        Assert.True(queue.CanAccept(cmd1));
        queue.Receive(cmd1);
        queue.Enqueue(cmd2);

        Assert.True(queue.TryDequeue(out var first));
        Assert.Same(cmd1, first);
        Assert.True(queue.TryDequeue(out var second));
        Assert.Same(cmd2, second);
        Assert.False(queue.TryDequeue(out var empty));
        Assert.Null(empty);
    }

    [Fact]
    public void Capacity_LimitsQueueSize()
    {
        var queue = new CommandQueue(1);
        var cmd1 = new Mock<ICommand>().Object;
        var cmd2 = new Mock<ICommand>().Object;

        Assert.True(queue.CanAccept(cmd1));
        queue.Enqueue(cmd1);
        Assert.False(queue.CanAccept(cmd2));
        Assert.Throws<InvalidOperationException>(() => queue.Enqueue(cmd2));
    }

    [Fact]
    public void ConstructorAndMethods_InvalidArguments_ThrowExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CommandQueue(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CommandQueue(-5));

        var queue = new CommandQueue();
        Assert.Throws<ArgumentNullException>(() => queue.CanAccept(null!));
        Assert.Throws<ArgumentNullException>(() => queue.Enqueue(null!));
        Assert.Throws<ArgumentNullException>(() => queue.Receive(null!));
    }
}
