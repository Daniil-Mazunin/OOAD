using System.Globalization;
using System.Text;

namespace Game;

internal static class CollisionDatasetLoader
{
    private const int SupportedVersion = 1;

    public static CollisionTreeClassifier Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);

        int? version = null, maxSpeed = null;
        string[]? shapeIds = null;
        DiscreteBounds?[]? shapeBounds = null;
        var root = new CollisionTreeClassifier.TreeNode();
        var leaf = new CollisionTreeClassifier.TreeNode();

        string[] RequireShapes() =>
            shapeIds ?? throw new InvalidDataException("SHAPES header must precede shape and collision records.");

        var handlers = new Dictionary<string, Action<string[]>>(StringComparer.Ordinal)
        {
            ["VERSION"] = t =>
            {
                Ensure(version is null, "Duplicate VERSION header.");
                ExpectCount(t, 2);
                Ensure(ParseInt(t[1]) == SupportedVersion, $"Unsupported collision data version {t[1]}.");
                version = SupportedVersion;
            },
            ["MAX_SPEED"] = t =>
            {
                Ensure(maxSpeed is null, "Duplicate MAX_SPEED header.");
                ExpectCount(t, 2);
                maxSpeed = ParseInRange(t[1], 0, int.MaxValue, "MAX_SPEED");
            },
            ["SHAPES"] = t =>
            {
                Ensure(shapeIds is null, "Duplicate SHAPES header.");
                ExpectCount(t, 2);
                int count = ParseInRange(t[1], 1, int.MaxValue, "SHAPES");
                shapeIds = new string[count];
                shapeBounds = new DiscreteBounds?[count * CollisionTreeClassifier.OrientationCount];
            },
            ["SHAPE"] = t =>
            {
                var ids = RequireShapes();
                ExpectCount(t, 3);
                int idx = ParseInRange(t[1], 0, ids.Length - 1, "shape");
                Ensure(ids[idx] is null, $"Duplicate shape index {idx}.");
                Ensure(!string.IsNullOrWhiteSpace(t[2]), "Shape identifier cannot be empty.");
                ids[idx] = t[2];
            },
            ["BOUNDS"] = t =>
            {
                var ids = RequireShapes();
                ExpectCount(t, 7);
                int s = ParseInRange(t[1], 0, ids.Length - 1, "shape");
                int a = ParseInRange(t[2], 0, CollisionTreeClassifier.OrientationCount - 1, "angle");
                int minX = ParseInt(t[3]), minY = ParseInt(t[4]), maxX = ParseInt(t[5]), maxY = ParseInt(t[6]);
                Ensure(minX <= maxX && minY <= maxY, "Invalid shape bounding box.");

                int slot = s * CollisionTreeClassifier.OrientationCount + a;
                Ensure(shapeBounds![slot] is null, $"Duplicate bounds definition for shape {s}, angle {a}.");
                shapeBounds[slot] = new DiscreteBounds(minX, minY, maxX, maxY);
            },
            ["C"] = t => AddCollisions(
                t,
                RequireShapes().Length,
                maxSpeed ?? throw new InvalidDataException("MAX_SPEED header must precede collision records."),
                root,
                leaf)
        };

        foreach (var line in ReadNonEmptyLines(reader))
        {
            var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Ensure(handlers.TryGetValue(tokens[0], out var handle), $"Unknown record type '{tokens[0]}'.");
            handle!(tokens);
        }

        Ensure(version is not null && maxSpeed is not null && shapeIds is not null && shapeBounds is not null, "Incomplete collision dataset header.");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Ensure(!shapeIds!.Any(id => string.IsNullOrWhiteSpace(id) || !seen.Add(id)), "Missing or duplicate shape definition.");
        Ensure(!shapeBounds!.Any(bounds => bounds is null), "Incomplete shape bounds definitions.");

        return new CollisionTreeClassifier(maxSpeed!.Value, shapeIds!, shapeBounds!.Select(b => b!.Value).ToArray(), root);
    }

    private static IEnumerable<string> ReadNonEmptyLines(StreamReader reader) =>
        Enumerable.Range(0, int.MaxValue)
            .Select(_ => reader.ReadLine())
            .TakeWhile(raw => raw is not null)
            .Select(raw => raw!.Trim())
            .Where(line => line.Length > 0);

    private static void AddCollisions(
        string[] t,
        int shapeCount,
        int maxSpeed,
        CollisionTreeClassifier.TreeNode root,
        CollisionTreeClassifier.TreeNode leaf)
    {
        Ensure(t.Length >= 9 && (t.Length - 7) % 2 == 0, "Invalid collision record format.");

        int sA = ParseInRange(t[1], 0, shapeCount - 1, "shape");
        int aA = ParseInRange(t[2], 0, CollisionTreeClassifier.OrientationCount - 1, "angle");
        int sB = ParseInRange(t[3], 0, shapeCount - 1, "shape");
        int aB = ParseInRange(t[4], 0, CollisionTreeClassifier.OrientationCount - 1, "angle");
        int dvx = ParseInRange(t[5], -maxSpeed, maxSpeed, "relative velocity");
        int dvy = ParseInRange(t[6], -maxSpeed, maxSpeed, "relative velocity");

        var prefix = root.GetOrAdd(sA).GetOrAdd(aA).GetOrAdd(sB).GetOrAdd(aB).GetOrAdd(dvx).GetOrAdd(dvy);
        foreach (var i in Enumerable.Range(0, (t.Length - 7) / 2))
            prefix.GetOrAdd(ParseInt(t[7 + i * 2])).SetLeaf(ParseInt(t[8 + i * 2]), leaf);
    }

    private static void ExpectCount(string[] tokens, int expected) =>
        Ensure(tokens.Length == expected, $"Expected {expected} tokens for '{tokens[0]}', found {tokens.Length}.");

    private static void Ensure(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    private static int ParseInRange(string token, int min, int max, string name)
    {
        int value = ParseInt(token);
        Ensure(value >= min && value <= max, $"Value '{name}' ({value}) is out of range [{min}..{max}].");
        return value;
    }

    private static int ParseInt(string token) =>
        int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDataException($"Expected integer token, found '{token}'.");
}
