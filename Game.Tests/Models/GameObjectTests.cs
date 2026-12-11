using Xunit;

namespace Game.Tests;

public class GameObjectTests
{
    [Fact]
    public void Indexer_SetsAndRetrievesValue()
    {
        IUObject obj = new GameObject();
        var position = new Vector(new[] { 1, 2 });

        obj["Position"] = position;

        Assert.Same(position, obj["Position"]);
    }

    [Fact]
    public void Constructor_WithExistingDictionary_UsesProvidedBackingStore()
    {
        var dict = new Dictionary<string, object> { ["Speed"] = 42 };
        var obj = new GameObject(dict);

        Assert.Equal(42, obj["Speed"]);
    }

    [Fact]
    public void Constructor_NullDictionary_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new GameObject(null!));
    }

    [Fact]
    public void IndexerGet_MissingKey_ThrowsKeyNotFoundException()
    {
        var obj = new GameObject();

        Assert.Throws<KeyNotFoundException>(() => _ = obj["Missing"]);
    }

    [Fact]
    public void IndexerGet_NullOrWhitespaceKey_ThrowsArgumentException()
    {
        var obj = new GameObject();

        Assert.Throws<ArgumentNullException>(() => _ = obj[null!]);
        Assert.Throws<ArgumentException>(() => _ = obj[" "]);
    }

    [Fact]
    public void IndexerSet_InvalidArguments_ThrowsArgumentException()
    {
        var obj = new GameObject();

        Assert.Throws<ArgumentNullException>(() => obj[null!] = 1);
        Assert.Throws<ArgumentException>(() => obj[" "] = 1);
        Assert.Throws<ArgumentNullException>(() => obj["Key"] = null!);
    }

    [Fact]
    public void TryGetValue_ReturnsTrueWhenPresentAndFalseWhenMissing()
    {
        var obj = new GameObject();
        obj["Angle"] = 3;

        Assert.True(obj.TryGetValue("Angle", out var found));
        Assert.Equal(3, found);
        Assert.False(obj.TryGetValue("Missing", out var missing));
        Assert.Null(missing);
    }

    [Fact]
    public void TryGetValue_NullOrWhitespaceKey_ThrowsArgumentException()
    {
        var obj = new GameObject();

        Assert.Throws<ArgumentNullException>(() => obj.TryGetValue(null!, out _));
        Assert.Throws<ArgumentException>(() => obj.TryGetValue(" ", out _));
    }
}
