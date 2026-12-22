namespace Game;

public sealed class RegisterIoCDependencyCollisionMovement(
    Action<IUObject, CollisionVector> updateIndex,
    ICollisionCandidates candidates,
    Func<long> candidateVersion,
    Func<IBoundedCollisionClassifier> captureClassifier,
    Func<IUObject, bool> isActive,
    Func<IUObject, object> getMovementLifetime,
    ICollisionReactions reactions,
    IEqualityComparer<IUObject> identity,
    Func<IUObject, ICollisionBody> adapt) : ICommand
{
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.MoveWithCollisions",
            (object[] args) => ResolveMovement((IUObject)args[0])).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Macro.MoveWithCollisions",
            (object[] args) => ResolveRepeat((IRepeatableMovement)args[0], (ICommand)args[1])).Execute();
    }

    private ICommand ResolveMovement(IUObject subject)
    {
        var movement = Ioc.Resolve<ICommand>("Commands.Move", subject);
        var source = adapt(subject);
        var lifetime = getMovementLifetime(subject);
        var indexed = isActive(subject);
        var checks = new CollisionChecks(
            subject, source, candidates, candidateVersion, identity, adapt, captureClassifier, isActive, reactions);

        return new MoveWithCollisionsCommand(movement, () => source.Position, step =>
        {
            updateIndex(subject, step.End);
            indexed = true;
            checks.Check(step);
        }, () => ReferenceEquals(lifetime, getMovementLifetime(subject)) && (!indexed || isActive(subject)));
    }

    private static ICommand ResolveRepeat(IRepeatableMovement movement, ICommand continuation) =>
        new MoveWithCollisionsCommand.RepeatCommand(movement, movement.CanMove, continuation);
}
