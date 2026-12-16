namespace Game;

public class CollisionTreeClassifier : ICollisionClassifier
{
    public const int OrientationCount = 8;

    private readonly int _maxRelativeSpeed;
    private readonly Dictionary<string, int> _shapeIndices;
    private readonly DiscreteBounds[] _shapeBounds;
    private readonly TreeNode _root;

    internal CollisionTreeClassifier(int maxRelativeSpeed, string[] shapeIds, DiscreteBounds[] shapeBounds, TreeNode root)
    {
        _maxRelativeSpeed = maxRelativeSpeed;
        ShapeIds = shapeIds;
        _shapeIndices = shapeIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
        _shapeBounds = shapeBounds;
        _root = root;
    }

    public int MaxRelativeSpeed => _maxRelativeSpeed;
    public IReadOnlyList<string> ShapeIds { get; }

    public static CollisionTreeClassifier Load(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        using var stream = File.OpenRead(filePath);
        return Load(stream);
    }

    public static CollisionTreeClassifier Load(Stream stream) => CollisionDatasetLoader.Load(stream);

    public DiscreteBounds GetBounds(string shapeId, Angle angle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shapeId);
        ArgumentNullException.ThrowIfNull(angle);
        return _shapeBounds[RequireShapeIndex(shapeId) * OrientationCount + NormalizeAngle(angle)];
    }

    public bool HasCollision(ICollidable first, ICollidable second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        Ensure2D(first, nameof(first));
        Ensure2D(second, nameof(second));

        int sA = RequireShapeIndex(first.Shape), sB = RequireShapeIndex(second.Shape);
        int aA = NormalizeAngle(first.Angle), aB = NormalizeAngle(second.Angle);
        DiscreteBounds bA = _shapeBounds[sA * OrientationCount + aA], bB = _shapeBounds[sB * OrientationCount + aB];

        int dx = second.Position[0] - first.Position[0], dy = second.Position[1] - first.Position[1];
        int dvx = second.Speed[0] - first.Speed[0], dvy = second.Speed[1] - first.Speed[1];

        if (!bA.OverlapsSwept(bB, dx, dy, dvx, dvy)) return false;

        if (Math.Abs(dvx) > _maxRelativeSpeed || Math.Abs(dvy) > _maxRelativeSpeed)
            throw new ArgumentOutOfRangeException(nameof(second), $"Relative speed ({dvx}, {dvy}) exceeds classifier limit {_maxRelativeSpeed}.");

        Span<int> path = [sA, aA, sB, aB, dvx, dvy, dx, dy];
        return Walk(_root, path);
    }

    private int RequireShapeIndex(string shapeId) => _shapeIndices.TryGetValue(shapeId, out var index)
        ? index
        : throw new KeyNotFoundException($"Shape '{shapeId}' is not registered in the collision classifier.");

    private static bool Walk(TreeNode node, ReadOnlySpan<int> path) => path.IsEmpty
        || (node.TryGet(path[0], out var child) && Walk(child!, path[1..]));

    private static int NormalizeAngle(Angle angle) => ((angle.Numerator % OrientationCount) + OrientationCount) % OrientationCount;

    private static void Ensure2D(ICollidable item, string param)
    {
        if (item.Position.Length != 2 || item.Speed.Length != 2)
            throw new ArgumentException("Vector must be two-dimensional.", param);
    }

    internal sealed class TreeNode
    {
        private Dictionary<int, TreeNode>? _children;
        public TreeNode GetOrAdd(int key) => (_children ??= new()).TryGetValue(key, out var child) ? child : _children[key] = new();
        public void SetLeaf(int key, TreeNode leaf) => (_children ??= new())[key] = leaf;
        public bool TryGet(int key, out TreeNode? child) { child = null; return _children is not null && _children.TryGetValue(key, out child); }
    }
}
