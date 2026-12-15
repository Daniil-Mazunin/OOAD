using Moq;
using Xunit;

namespace Game.Tests;

public class MovementSegmentAndFrameTests
{
    [Fact]
    public void GridPoint_ExposesCoordinates()
    {
        var point = new GridPoint(3, -4);
        Assert.Equal(3, point.X);
        Assert.Equal(-4, point.Y);
    }

    [Fact]
    public void MovementSegment_ValidatesDimensionsAndExposesDelta()
    {
        var start = new Vector(new[] { 1, 2 });
        var end = new Vector(new[] { 4, -3 });
        var segment = new MovementSegment(start, end);

        Assert.Equal(start, segment.Start);
        Assert.Equal(end, segment.End);
        Assert.Equal(3, segment.DeltaX);
        Assert.Equal(-5, segment.DeltaY);
        Assert.Equal(new Vector(new[] { 3, -5 }), segment.DeltaVector);

        Assert.Throws<ArgumentNullException>(() => new MovementSegment(null!, end));
        Assert.Throws<ArgumentNullException>(() => new MovementSegment(start, null!));
        Assert.Throws<ArgumentException>(() => new MovementSegment(new Vector(new[] { 1 }), end));
        Assert.Throws<ArgumentException>(() => new MovementSegment(start, new Vector(new[] { 1, 2, 3 })));
    }

    [Fact]
    public void CollisionFrame_TracksTickSegmentsAndResetsOnNextTick()
    {
        var frame = new CollisionFrame();
        var shipA = new GameObject();
        var shipB = new GameObject();

        var startA = new Vector(new[] { 0, 0 });
        var speedA = new Vector(new[] { 2, 0 });
        var endA = new Vector(new[] { 2, 0 });

        frame.BeginObjectStep(shipA, startA);
        var completedA = frame.CompleteObjectStep(shipA, endA, speedA);

        Assert.Equal(new MovementSegment(startA, endA), completedA);
        Assert.True(frame.TryGetCompletedSegment(shipA, out var stored));
        Assert.Equal(completedA, stored);

        var collidableA = new Mock<ICollidable>();
        collidableA.SetupGet(c => c.Position).Returns(endA);
        collidableA.SetupGet(c => c.Speed).Returns(speedA);
        Assert.Equal(completedA, frame.GetSegmentForTick(shipA, collidableA.Object));

        var collidableB = new Mock<ICollidable>();
        collidableB.SetupGet(c => c.Position).Returns(new Vector(new[] { 5, 5 }));
        collidableB.SetupGet(c => c.Speed).Returns(new Vector(new[] { 1, 1 }));
        Assert.Equal(
            new MovementSegment(new Vector(new[] { 5, 5 }), new Vector(new[] { 6, 6 })),
            frame.GetSegmentForTick(shipB, collidableB.Object));

        frame.MarkPairReported(shipA, shipB);
        Assert.True(frame.IsPairReported(shipA, shipB));
        Assert.True(frame.IsPairReported(shipB, shipA));
        Assert.False(frame.IsPairReported(new GameObject(), shipA));

        frame.BeginObjectStep(shipA, endA);
        Assert.False(frame.TryGetCompletedSegment(shipA, out _));
        Assert.False(frame.IsPairReported(shipA, shipB));

        var fallbackCompleted = frame.CompleteObjectStep(shipB, new Vector(new[] { 6, 6 }), new Vector(new[] { 1, 1 }));
        Assert.Equal(new MovementSegment(new Vector(new[] { 5, 5 }), new Vector(new[] { 6, 6 })), fallbackCompleted);

        frame.MarkPairReported(shipA, shipB);
        frame.BeginTick();
        Assert.False(frame.TryGetCompletedSegment(shipB, out _));
        Assert.False(frame.IsPairReported(shipA, shipB));
    }
}
