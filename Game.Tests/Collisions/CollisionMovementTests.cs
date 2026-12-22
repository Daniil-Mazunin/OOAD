using Moq;

namespace Game.Tests.Collisions;

public class CollisionMovementTests : CollisionMovementScope
{
    [Fact]
    public void RepeatedMovementUpdatesTargetsAndStopsThroughStandardActions()
    {
        var moving = AddBody(0, 1);
        var first = AddBody(1, 0);
        var hits = new List<(IUObject, IUObject, int)>();
        Reactions.RegisterReaction("Point", "Point", (subject, target) =>
            hits.Add((subject, target, Bodies[subject].Position[0])));

        Start(moving);
        NextTick().Execute();
        Grid.Remove(first);
        var second = AddBody(2, 0);
        NextTick().Execute();
        Grid.Remove(second);
        NextTick().Execute();
        Stop(moving);
        NextTick().Execute();
        var hasPendingTick = Queue.TryDequeue(out _);

        Assert.Equal([(moving, first, 1), (moving, second, 2)], hits);
        Assert.Equal(3, Bodies[moving].Position[0]);
        Assert.False(hasPendingTick);
    }

    [Fact]
    public void FailureInMovementDoesNotCheckCollisionsOrEnqueueAnotherTick()
    {
        var moving = AddBody(0, 1);
        AddBody(0, 0);
        var hits = new List<IUObject>();
        Reactions.RegisterReaction("Point", "Point", (_, target) => hits.Add(target));
        Mock.Get(Bodies[moving]).SetupSet(body => body.Position = It.IsAny<Vector>())
            .Throws(new InvalidOperationException("The position update failed."));
        var version = Grid.Version;
        Start(moving);

        var error = Record.Exception(() => NextTick().Execute());
        var hasPendingTick = Queue.TryDequeue(out _);

        Assert.Equal("The position update failed.", Assert.IsType<InvalidOperationException>(error).Message);
        Assert.Empty(hits);
        Assert.Equal(version, Grid.Version);
        Assert.False(hasPendingTick);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReactionSkipsLaterContactsWithRemovedObjects(bool removeSubject)
    {
        var moving = AddBody(0, 1);
        var targets = new[] { AddBody(1, 0), AddBody(1, 0) };
        var hits = new List<IUObject>();
        Reactions.RegisterReaction("Point", "Point", (subject, target) =>
        {
            hits.Add(target);
            Grid.Remove(removeSubject ? subject : targets.Single(other => !ReferenceEquals(other, target)));
        });
        Start(moving);

        NextTick().Execute();
        var repeatQueued = Queue.TryDequeue(out _);

        Assert.Single(hits);
        Assert.Equal(!removeSubject, repeatQueued);
    }

    [Fact]
    public void ChildRegistrationsPreserveParentMovement()
    {
        var body = AddBody(0, 1);

        var childMove = Ioc.Resolve<ICommand>($"Commands.{Operation}", body);
        SetScope(Parent);
        var parentMove = Ioc.Resolve<ICommand>("Commands.Move", body);
        var parentCommandError = Record.Exception(() => Ioc.Resolve<ICommand>($"Commands.{Operation}", body));
        var parentMacroError = Record.Exception(() => Ioc.Resolve<ICommand>($"Macro.{Operation}"));

        Assert.IsType<MoveWithCollisionsCommand>(childMove);
        Assert.IsType<MoveCommand>(parentMove);
        Assert.IsType<Exception>(parentCommandError);
        Assert.IsType<Exception>(parentMacroError);
    }
}

public class CollisionSweepTests() : CollisionMovementScope(2)
{
    [Theory]
    [InlineData(5, -10, 0, 0, true)]
    [InlineData(0, 1, 8, 9, false)]
    public void QueuedBodiesCheckRelativeContactAcrossMultipleCells(
        int start, int speed, int targetPosition, int targetSpeed, bool targetHitsBack)
    {
        var moving = AddBody(start, speed);
        var target = AddBody(targetPosition, targetSpeed);
        var hits = new List<(IUObject Subject, IUObject Target)>();
        Reactions.RegisterReaction("Point", "Point", (subject, candidate) => hits.Add((subject, candidate)));
        (IUObject, IUObject)[] expected = targetHitsBack ? [(moving, target), (target, moving)] : [(moving, target)];
        Start(moving);
        Start(target);

        NextTick().Execute();
        NextTick().Execute();

        Assert.Equal(start + speed, Bodies[moving].Position[0]);
        Assert.Equal(expected, hits);
    }

    [Fact]
    public void MovementStopsAfterRemovingABodyIndexedByItsFirstStep()
    {
        var moving = AddBody(0, 1, index: false);
        Start(moving);
        NextTick().Execute();
        Grid.Remove(moving);

        NextTick().Execute();
        var repeatQueued = Queue.TryDequeue(out _);

        Assert.Equal(1, Bodies[moving].Position[0]);
        Assert.False(Grid.IsActive(moving));
        Assert.False(repeatQueued);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void RemovalBeforeTheFirstStepCancelsTheQueuedMovement(bool indexedAtStart, bool addAgain)
    {
        var moving = AddBody(0, 1, index: indexedAtStart);
        Start(moving);
        if (!indexedAtStart) Grid.Update(moving, default);
        Grid.Remove(moving);
        if (addAgain) Grid.Update(moving, default);

        NextTick().Execute();
        var repeatQueued = Queue.TryDequeue(out _);

        Assert.Equal(0, Bodies[moving].Position[0]);
        Assert.Equal(addAgain, Grid.IsActive(moving));
        Assert.False(repeatQueued);
    }
}

public class MoveWithCollisionsCommandTests
{
    [Fact]
    public void ReportsObservedDisplacementAfterMovement()
    {
        var expected = new CollisionStep(new(2, -3), new(5, -2));
        var position = expected.Start;
        var movement = new Mock<ICommand>();
        movement.Setup(command => command.Execute()).Callback(() => position = expected.End);
        var afterMovement = new Mock<Action<CollisionStep>>();
        var command = new MoveWithCollisionsCommand(movement.Object, () => position, afterMovement.Object);

        command.Execute();

        movement.Verify(operation => operation.Execute(), Times.Once);
        afterMovement.Verify(notify => notify(It.Is<CollisionStep>(step =>
            step == expected && step.Displacement == new CollisionVector(3, 1))), Times.Once);
        afterMovement.VerifyNoOtherCalls();
    }
}
