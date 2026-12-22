namespace Game;

public sealed class CollisionSpeedLimit
{
    public int Maximum { get; }

    public CollisionSpeedLimit(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximum);
        Maximum = maximum;
    }

    public void Validate(CollisionVector velocity)
    {
        ValidateComponent(velocity.X);
        ValidateComponent(velocity.Y);
    }

    private void ValidateComponent(long component)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(component, -(long)Maximum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(component, Maximum);
    }
}
