namespace Game.Tests.Collisions;

public class CollisionStateTableTests
{
    private static readonly RelativeMotion Contact = new(new(1, 2), new(1, -1));

    [Fact]
    public void RegistrationCapturesTheInputGeometry()
    {
        var table = new CollisionStateTable(new(1));
        var input = new List<CollisionVector> { Contact.Start };

        table.RegisterShapes("Zeta", "Alpha", [default], input);
        input.Clear();
        var contact = table.Intersects("Zeta", "Alpha", Contact);

        Assert.True(contact);
    }

    [Fact]
    public void EqualNamesStillUseTheRegisteredMinkowskiDifference()
    {
        var table = new CollisionStateTable(new(1));
        table.RegisterShapes("Alpha", "Alpha", [default], [Contact.Start]);

        var direct = table.Intersects("Alpha", "Alpha", Contact);
        var reversed = table.Intersects("Alpha", "Alpha", Contact.Reverse());

        Assert.True(direct);
        Assert.False(reversed);
    }

    [Fact]
    public void ReplacingGeometryRecalculatesReachAcrossPairs()
    {
        var table = new CollisionStateTable(new(1));
        table.RegisterShapes("Zeta", "Alpha", [default], [Contact.Start]);
        table.RegisterShapes("Zeta", "Other", [default], [new(1, 0)]);
        var initialReach = table.SearchReach;

        table.RegisterShapes("Alpha", "Zeta", [default], [default]);
        var finalReach = table.SearchReach;

        Assert.Equal(5UL, initialReach);
        Assert.Equal(4UL, finalReach);
    }

    [Fact]
    public async Task ConcurrentRegistrationsPublishBothOrientationsAndPreserveCapturedGeometry()
    {
        var table = new CollisionStateTable(new(0));
        table.RegisterShapes("Probe", "Target", [default], [default]);
        var initial = table.Capture();
        var targets = Enumerable.Range(1, 32).Select(value => (Name: $"Target{value}", Position: new CollisionVector(value, 0)))
            .ToArray();

        await Task.WhenAll(targets.Select(target =>
            Task.Run(() => table.RegisterShapes("Probe", target.Name, [default], [target.Position]))));
        table.RegisterShapes("Target", "Probe", [default], [new(-1, 0)]);
        var current = table.Capture();

        Assert.Equal(1UL, initial.SearchReach);
        Assert.True(initial.Intersects("Probe", "Target", default));
        Assert.False(current.Intersects("Probe", "Target", default));
        Assert.Equal(33UL, current.SearchReach);
        Assert.All(targets, target =>
        {
            var motion = new RelativeMotion(target.Position, default);
            Assert.False(initial.Intersects("Probe", target.Name, motion));
            Assert.True(current.Intersects("Probe", target.Name, motion));
            Assert.True(current.Intersects(target.Name, "Probe", motion.Reverse()));
        });
    }

    [Theory]
    [InlineData(" ", "Alpha", "first")]
    [InlineData("Alpha", null, "second")]
    public void RegistrationAndLookupRejectAbsentShapeNames(string? first, string? second, string parameter)
    {
        var table = new CollisionStateTable(new(1));

        var registrationError = Record.Exception(() => table.RegisterShapes(first!, second!, [default], [default]));
        var lookupError = Record.Exception(() => table.Intersects(first!, second!, default));

        Assert.Equal(parameter, Assert.IsAssignableFrom<ArgumentException>(registrationError).ParamName);
        Assert.Equal(parameter, Assert.IsAssignableFrom<ArgumentException>(lookupError).ParamName);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(0, -2)]
    public void RejectsOutOfRangeMotionForRegisteredAndUnknownPairs(int x, int y)
    {
        var table = new CollisionStateTable(new(1));
        var invalid = new RelativeMotion(default, new(x, y));
        table.RegisterShapes("Alpha", "Zeta", [default], [default]);

        var registeredError = Record.Exception(() => table.Intersects("Alpha", "Zeta", invalid));
        var unknownError = Record.Exception(() => table.Intersects("Other", "Zeta", invalid));

        Assert.IsType<ArgumentOutOfRangeException>(registeredError);
        Assert.IsType<ArgumentOutOfRangeException>(unknownError);
    }

    [Theory]
    [InlineData(true, typeof(ArgumentNullException))]
    [InlineData(false, typeof(ArgumentOutOfRangeException))]
    public void RejectedShapeDoesNotReplaceExistingRegistration(bool missingSource, Type exceptionType)
    {
        var table = new CollisionStateTable(new(1));
        table.RegisterShapes("Alpha", "Zeta", [default], [Contact.Start]);
        CollisionVector[]? source = missingSource ? null : [default];
        CollisionVector[] target = missingSource ? [Contact.Start] : [];
        var parameter = missingSource ? "source" : "target";

        var error = Record.Exception(() => table.RegisterShapes("Alpha", "Zeta", source!, target));
        var existingMatch = table.Intersects("Alpha", "Zeta", Contact);

        Assert.IsType(exceptionType, error);
        Assert.Equal(parameter, Assert.IsAssignableFrom<ArgumentException>(error).ParamName);
        Assert.True(existingMatch);
    }

    [Fact]
    public void NullSpeedLimitIsRejected()
    {
        CollisionSpeedLimit? limit = null;

        var error = Record.Exception(() => new CollisionStateTable(limit!));

        Assert.Equal("limit", Assert.IsType<ArgumentNullException>(error).ParamName);
    }

    [Fact]
    public void NegativeSpeedLimitIsInvalid()
    {
        const int invalidMaximum = -1;

        var error = Record.Exception(() => new CollisionSpeedLimit(invalidMaximum));

        Assert.Equal("maximum", Assert.IsType<ArgumentOutOfRangeException>(error).ParamName);
    }
}
