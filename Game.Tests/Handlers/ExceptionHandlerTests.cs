using Moq;
using Xunit;

namespace Game.Tests;

public class ExceptionHandlerTests
{
    [Fact]
    public void RethrowExceptionHandler_AttachesCommandAndRethrowsOriginalException()
    {
        var handler = new RethrowExceptionHandler();
        var cmd = new EmptyCommand();
        var exception = new InvalidOperationException("Boom");

        var thrown = Assert.Throws<InvalidOperationException>(() => handler.Handle(cmd, exception));

        Assert.Same(exception, thrown);
        Assert.Same(cmd, thrown.Data["Command"]);
    }

    [Fact]
    public void RethrowExceptionHandler_NullArguments_ThrowsArgumentNullException()
    {
        var handler = new RethrowExceptionHandler();

        Assert.Throws<ArgumentNullException>(() => handler.Handle(null!, new Exception()));
        Assert.Throws<ArgumentNullException>(() => handler.Handle(new EmptyCommand(), null!));
    }

    [Fact]
    public void ExceptionHandlerRegistry_ResolvesRegisteredAndDefaultHandlers()
    {
        var defaultHandler = new Mock<IExceptionHandler>();
        var customHandler = new Mock<IExceptionHandler>();
        var registry = new ExceptionHandlerRegistry(defaultHandler.Object);
        var command = new EmptyCommand();
        var exception = new InvalidOperationException();

        Assert.Same(defaultHandler.Object, registry.Resolve(command, exception));

        new RegisterExceptionHandlerCommand(
            registry,
            typeof(EmptyCommand),
            typeof(InvalidOperationException),
            customHandler.Object).Execute();

        Assert.Same(customHandler.Object, registry.Resolve(command, exception));
    }

    [Fact]
    public void ExceptionHandlerRegistry_InvalidArguments_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ExceptionHandlerRegistry(null!));

        var registry = new ExceptionHandlerRegistry();
        var handler = new Mock<IExceptionHandler>().Object;

        Assert.Throws<ArgumentNullException>(() => registry.Register(null!, typeof(Exception), handler));
        Assert.Throws<ArgumentNullException>(() => registry.Register(typeof(EmptyCommand), null!, handler));
        Assert.Throws<ArgumentNullException>(() => registry.Register(typeof(EmptyCommand), typeof(Exception), null!));
        Assert.Throws<ArgumentNullException>(() => registry.Resolve(null!, new Exception()));
        Assert.Throws<ArgumentNullException>(() => registry.Resolve(new EmptyCommand(), null!));
        Assert.Throws<ArgumentNullException>(() => new RegisterExceptionHandlerCommand(null!, typeof(EmptyCommand), typeof(Exception), handler));
        Assert.Throws<ArgumentNullException>(() => new RegisterExceptionHandlerCommand(registry, null!, typeof(Exception), handler));
        Assert.Throws<ArgumentNullException>(() => new RegisterExceptionHandlerCommand(registry, typeof(EmptyCommand), null!, handler));
        Assert.Throws<ArgumentNullException>(() => new RegisterExceptionHandlerCommand(registry, typeof(EmptyCommand), typeof(Exception), null!));
    }
}
