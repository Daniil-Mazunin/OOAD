namespace Game;

public sealed class MoveWithCollisionsCommand(
    ICommand movement,
    Func<CollisionVector> position,
    Action<CollisionStep> afterMovement,
    Func<bool>? canMove = null) : IRepeatableMovement
{
    public void Execute()
    {
        _ = CanMove() && ExecuteStep();
    }

    public bool CanMove() => canMove?.Invoke() ?? true;

    private bool ExecuteStep()
    {
        var start = position();
        movement.Execute();
        afterMovement(new CollisionStep(start, position()));
        return true;
    }

    internal sealed class RepeatCommand(ICommand step, Func<bool> canRepeat, ICommand continuation) : ICommand
    {
        public void Execute()
        {
            step.Execute();
            _ = canRepeat() && Continue();
        }

        private bool Continue()
        {
            continuation.Execute();
            return true;
        }
    }
}
