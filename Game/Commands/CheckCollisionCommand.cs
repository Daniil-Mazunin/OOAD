namespace Game;

public class CheckCollisionCommand<TCollidable> : ICommand
{
    private readonly TCollidable _first;
    private readonly TCollidable _second;
    private readonly Func<TCollidable, TCollidable, bool> _isColliding;
    private readonly Func<ICommand> _createCollisionCommand;

    public CheckCollisionCommand(
        TCollidable first,
        TCollidable second,
        Func<TCollidable, TCollidable, bool> isColliding,
        Func<ICommand> createCollisionCommand)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(isColliding);
        ArgumentNullException.ThrowIfNull(createCollisionCommand);

        _first = first;
        _second = second;
        _isColliding = isColliding;
        _createCollisionCommand = createCollisionCommand;
    }

    public void Execute()
    {
        if (_isColliding(_first, _second))
        {
            _createCollisionCommand().Execute();
        }
    }
}

public class CheckCollisionCommand : CheckCollisionCommand<ICircleCollidable>
{
    public CheckCollisionCommand(
        ICircleCollidable first,
        ICircleCollidable second,
        Func<ICircleCollidable, ICircleCollidable, bool> isColliding,
        Func<ICommand> createCollisionCommand)
        : base(first, second, isColliding, createCollisionCommand)
    {
    }

    public static bool CirclesIntersect(ICircleCollidable first, ICircleCollidable second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentOutOfRangeException.ThrowIfNegative(first.Radius);
        ArgumentOutOfRangeException.ThrowIfNegative(second.Radius);

        var firstPosition = first.Position;
        var secondPosition = second.Position;
        ArgumentNullException.ThrowIfNull(firstPosition);
        ArgumentNullException.ThrowIfNull(secondPosition);

        UInt128 distanceSquared = 0;
        foreach (var pair in firstPosition.ZipCoordinates(secondPosition))
        {
            var delta = Math.Abs((long)pair.First - pair.Second);
            distanceSquared += (UInt128)delta * (UInt128)delta;
        }

        var radiusSum = (UInt128)(ulong)first.Radius + (UInt128)(ulong)second.Radius;
        return distanceSquared <= radiusSum * radiusSum;
    }
}
