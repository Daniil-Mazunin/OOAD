using System.Text;
using Moq;
using Xunit;

namespace Game.Tests;

public class CollisionTreeClassifierTests
{
    private const string SampleDataset = """
        VERSION 1
        MAX_SPEED 4
        SHAPES 2
        SHAPE 0 Ship
        BOUNDS 0 0 -1 0 1 1
        BOUNDS 0 1 -1 -1 1 1
        BOUNDS 0 2 -1 -1 0 1
        BOUNDS 0 3 -1 -1 1 1
        BOUNDS 0 4 -1 -1 1 0
        BOUNDS 0 5 -1 -1 1 1
        BOUNDS 0 6 0 -1 1 1
        BOUNDS 0 7 -1 -1 1 1
        SHAPE 1 Torpedo
        BOUNDS 1 0 0 0 0 0
        BOUNDS 1 1 0 0 0 0
        BOUNDS 1 2 0 0 0 0
        BOUNDS 1 3 0 0 0 0
        BOUNDS 1 4 0 0 0 0
        BOUNDS 1 5 0 0 0 0
        BOUNDS 1 6 0 0 0 0
        BOUNDS 1 7 0 0 0 0
        C 0 0 1 0 -4 0 2 0 3 0
        C 0 0 1 0 0 0 -1 0 0 0 1 0 0 1
        C 0 0 1 0 0 0 -1 1
        """;

    private static CollisionTreeClassifier LoadSample(string content = SampleDataset)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return CollisionTreeClassifier.Load(stream);
    }

    private static ICollidable CreateCollidable(int x, int y, int vx, int vy, string shape, int angle = 0)
    {
        var mock = new Mock<ICollidable>();
        mock.SetupGet(c => c.Position).Returns(new Vector(new[] { x, y }));
        mock.SetupGet(c => c.Speed).Returns(new Vector(new[] { vx, vy }));
        mock.SetupGet(c => c.Shape).Returns(shape);
        mock.SetupGet(c => c.Angle).Returns(new Angle(angle));
        return mock.Object;
    }

    [Fact]
    public void Load_FromFileAndStream_PopulatesMetadataAndDetectsCollisionsInTree()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"tree_collision_{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(tempFile, SampleDataset);
            var classifier = CollisionTreeClassifier.Load(tempFile);

            Assert.Equal(4, classifier.MaxRelativeSpeed);
            Assert.Equal(new[] { "Ship", "Torpedo" }, classifier.ShapeIds);
            Assert.Equal(new DiscreteBounds(-1, 0, 1, 1), classifier.GetBounds("Ship", new Angle(0)));
            Assert.Equal(new DiscreteBounds(-1, -1, 1, 0), classifier.GetBounds("Ship", new Angle(-4)));

            var ship = CreateCollidable(2, 0, 2, 0, "Ship", 0);
            var collidingTorpedo = CreateCollidable(4, 0, -2, 0, "Torpedo", 0);
            var missingTorpedo = CreateCollidable(4, 2, -2, 0, "Torpedo", 0);

            Assert.True(classifier.HasCollision(ship, collidingTorpedo));
            Assert.False(classifier.HasCollision(ship, missingTorpedo));
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void HasCollision_FarApartObjects_ReturnsFalseBeforeSpeedCheck()
    {
        var classifier = LoadSample();
        var ship = CreateCollidable(0, 0, 0, 0, "Ship");
        var farTorpedo = CreateCollidable(500, 500, 30, 30, "Torpedo");

        Assert.False(classifier.HasCollision(ship, farTorpedo));
    }

    [Fact]
    public void HasCollision_InvalidInputs_ThrowsExpectedExceptions()
    {
        var classifier = LoadSample();
        var valid = CreateCollidable(0, 0, 0, 0, "Ship");

        Assert.Throws<ArgumentNullException>(() => classifier.HasCollision(null!, valid));
        Assert.Throws<ArgumentNullException>(() => classifier.HasCollision(valid, null!));

        var unknown = CreateCollidable(0, 0, 0, 0, "Cruiser");
        Assert.Throws<KeyNotFoundException>(() => classifier.HasCollision(unknown, valid));
        Assert.Throws<KeyNotFoundException>(() => classifier.HasCollision(valid, unknown));

        var tooFast = CreateCollidable(1, 0, -10, 0, "Torpedo");
        Assert.Throws<ArgumentOutOfRangeException>(() => classifier.HasCollision(valid, tooFast));

        var badDim = new Mock<ICollidable>();
        badDim.SetupGet(c => c.Position).Returns(new Vector(new[] { 1, 2, 3 }));
        badDim.SetupGet(c => c.Speed).Returns(new Vector(new[] { 0, 0 }));
        badDim.SetupGet(c => c.Shape).Returns("Ship");
        badDim.SetupGet(c => c.Angle).Returns(new Angle(0));
        Assert.Throws<ArgumentException>(() => classifier.HasCollision(badDim.Object, valid));
    }

    [Fact]
    public void GetBounds_InvalidInputs_ThrowsExpectedExceptions()
    {
        var classifier = LoadSample();

        Assert.Throws<ArgumentException>(() => classifier.GetBounds("", new Angle(0)));
        Assert.Throws<ArgumentNullException>(() => classifier.GetBounds("Ship", null!));
        Assert.Throws<KeyNotFoundException>(() => classifier.GetBounds("Unknown", new Angle(0)));
    }

    [Theory]
    [InlineData("VERSION 2\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED -1\nSHAPES 1\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 2 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nBOUNDS 0 9 0 0 0 0\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nBOUNDS 0 0 5 0 1 0\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nC 0 0 0 0 0 0 1")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nC 0 0 0 0 5 0 0 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nC 0 0 0 0 0 5 0 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE -1 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nUNKNOWN 1")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nSHAPE 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 abc\nC 0 0 0 0 0 0 x 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 1\nSHAPE 0 A\nBOUNDS 0 0 0 0 0 0\nBOUNDS 0 0 0 0 0 0")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 2\nSHAPE 0 A\nSHAPE 0 B")]
    [InlineData("VERSION 1\nMAX_SPEED 1\nSHAPES 2\nSHAPE 0 A\nSHAPE 1 A")]
    public void Load_MalformedContent_ThrowsInvalidDataException(string malformed)
    {
        Assert.Throws<InvalidDataException>(() => LoadSample(malformed));
    }

    [Fact]
    public void Load_InvalidPathOrStream_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentException>(() => CollisionTreeClassifier.Load(" "));
        Assert.Throws<ArgumentNullException>(() => CollisionTreeClassifier.Load((Stream)null!));
    }
}
