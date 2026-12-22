using System.Collections.Immutable;
using Moq;

namespace Game.Tests.Collisions;

public class CollisionChecksTests
{
    [Fact]
    public void RebuildsPreparedChecksOnlyWhenCandidateVersionOrReachChanges()
    {
        var subject = new GameObject();
        var equivalentSubject = new GameObject();
        var first = new GameObject();
        var second = new GameObject();
        var source = new Mock<ICollisionCandidates>();
        var candidates = ImmutableHashSet.Create<IUObject>(equivalentSubject, first);
        source.Setup(provider => provider.At(It.IsAny<CollisionVector>(), It.IsAny<ulong>())).Returns(() => candidates);
        var identity = new Mock<IEqualityComparer<IUObject>>();
        identity.Setup(rule => rule.Equals(equivalentSubject, subject)).Returns(true);
        var version = 0L;
        var hits = new List<IUObject>();
        var geometry = Mock.Of<ICollisionBody>(body => body.Shape == "Point");
        var adapted = new List<IUObject>();
        var reach = 0UL;
        var classifier = new Mock<IBoundedCollisionClassifier>();
        classifier.SetupGet(table => table.SearchReach).Returns(() => reach);
        classifier.Setup(table => table.Intersects("Point", "Point", It.IsAny<RelativeMotion>())).Returns(true);
        var checks = new CollisionChecks(subject, geometry, source.Object, () => version, identity.Object,
            candidate => { adapted.Add(candidate); return geometry; },
            () => classifier.Object, _ => true, new CollisionReactionTable((_, target) => hits.Add(target)));

        checks.Check(new(default, new(1, 0)));
        checks.Check(new(new(1, 0), new(2, 0)));

        candidates = ImmutableHashSet.Create<IUObject>(equivalentSubject, second);
        version++;
        checks.Check(new(new(2, 0), new(3, 0)));

        candidates = ImmutableHashSet.Create<IUObject>(equivalentSubject, first);
        reach = 8;
        checks.Check(new(new(3, 0), new(4, 0)));

        Assert.Equal([first, first, second, first], hits);
        Assert.Equal([first, second, first], adapted);
        source.Verify(provider => provider.At(It.IsAny<CollisionVector>(), 0), Times.Exactly(2));
        source.Verify(provider => provider.At(It.IsAny<CollisionVector>(), 8), Times.Once);
    }

    [Fact]
    public void CandidateQueryAndPairCheckUseTheSameClassifierDuringRegistration()
    {
        var subject = new GameObject();
        var target = new GameObject();
        var table = new CollisionStateTable(new(0));
        table.RegisterShapes("First", "Second", [default], [default]);
        var sourceBody = Mock.Of<ICollisionBody>(body => body.Shape == "First");
        var targetBody = Mock.Of<ICollisionBody>(body => body.Shape == "Second");
        var candidates = new Mock<ICollisionCandidates>();
        candidates.Setup(source => source.At(default, 1))
            .Callback(() => table.RegisterShapes("Second", "First", [default], [new(-10, 0)]))
            .Returns(ImmutableHashSet.Create<IUObject>(target));
        var reactions = new Mock<ICollisionReactions>();
        var checks = new CollisionChecks(subject, sourceBody, candidates.Object, () => 0,
            ReferenceEqualityComparer.Instance, _ => targetBody, table.Capture, _ => true, reactions.Object);

        checks.Check(default);
        var current = table.Capture();

        candidates.Verify(source => source.At(default, 1), Times.Once);
        reactions.Verify(table => table.React("First", "Second", subject, target), Times.Once);
        Assert.Equal(11UL, current.SearchReach);
        Assert.False(current.Intersects("First", "Second", default));
    }

    [Fact]
    public void ClassifiesRepresentableRelativeMotionWhenEndpointDifferenceExceedsInt64()
    {
        var subject = new GameObject();
        var target = new GameObject();
        var targetPosition = new CollisionVector(-1, 0);
        var step = new CollisionStep(new(long.MaxValue - 5, 0), new(long.MaxValue, 0));
        var grid = new CollisionGrid(1, ReferenceEqualityComparer.Instance);
        grid.Update(target, targetPosition);
        var table = new CollisionStateTable(new(5));
        table.RegisterShapes("Source", "Target", [new(-1, 0)], [new(long.MaxValue, 0)]);
        var sourceBody = Mock.Of<ICollisionBody>(body => body.Shape == "Source");
        var targetBody = Mock.Of<ICollisionBody>(body => body.Shape == "Target" && body.Position == targetPosition);
        var reactions = new Mock<ICollisionReactions>();
        var checks = new CollisionChecks(subject, sourceBody, grid, () => grid.Version,
            ReferenceEqualityComparer.Instance, _ => targetBody, table.Capture, _ => true, reactions.Object);

        checks.Check(step);

        reactions.Verify(table => table.React("Source", "Target", subject, target), Times.Once);
    }
}
