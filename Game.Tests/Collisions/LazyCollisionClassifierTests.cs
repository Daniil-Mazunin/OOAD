using System.Text;
using Moq;
using Xunit;

namespace Game.Tests;

public class LazyCollisionClassifierTests
{
    private const string SampleDataset = """
        VERSION 1
        MAX_SPEED 2
        SHAPES 1
        SHAPE 0 Torpedo
        BOUNDS 0 0 0 0 0 0
        BOUNDS 0 1 0 0 0 0
        BOUNDS 0 2 0 0 0 0
        BOUNDS 0 3 0 0 0 0
        BOUNDS 0 4 0 0 0 0
        BOUNDS 0 5 0 0 0 0
        BOUNDS 0 6 0 0 0 0
        BOUNDS 0 7 0 0 0 0
        C 0 0 0 0 0 0 0 0
        """;

    [Fact]
    public void Constructor_InvalidInputs_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentException>(() => new LazyCollisionClassifier(" "));
        Assert.Throws<ArgumentNullException>(() => new LazyCollisionClassifier((Func<CollisionTreeClassifier>)null!));
    }

    [Fact]
    public void FactoryConstructor_DefersLoadingUntilFirstQuery()
    {
        var loadCalls = 0;
        var lazy = new LazyCollisionClassifier(() =>
        {
            loadCalls++;
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(SampleDataset));
            return CollisionTreeClassifier.Load(stream);
        });

        Assert.False(lazy.IsLoaded);
        Assert.Equal(0, loadCalls);

        var bounds = lazy.GetBounds("Torpedo", new Angle(0));
        Assert.Equal(new DiscreteBounds(0, 0, 0, 0), bounds);
        Assert.True(lazy.IsLoaded);
        Assert.Equal(1, loadCalls);

        var objA = new Mock<ICollidable>();
        objA.SetupGet(c => c.Position).Returns(new Vector(new[] { 1, 1 }));
        objA.SetupGet(c => c.Speed).Returns(new Vector(new[] { 0, 0 }));
        objA.SetupGet(c => c.Shape).Returns("Torpedo");
        objA.SetupGet(c => c.Angle).Returns(new Angle(0));

        Assert.True(lazy.HasCollision(objA.Object, objA.Object));
        Assert.Equal(1, loadCalls);
    }

    [Fact]
    public void FileConstructor_DefersReadingUntilFirstUse()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"lazy_collision_{Guid.NewGuid():N}.txt");

        try
        {
            var lazy = new LazyCollisionClassifier(tempFile);
            Assert.False(lazy.IsLoaded);

            File.WriteAllText(tempFile, SampleDataset);
            Assert.False(lazy.IsLoaded);

            Assert.Equal(new DiscreteBounds(0, 0, 0, 0), lazy.GetBounds("Torpedo", new Angle(0)));
            Assert.True(lazy.IsLoaded);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
