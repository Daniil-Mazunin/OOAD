namespace Game;

public class AabbTree : ISpatialIndex
{
    private const int DefaultFatMargin = 0;
    private const int MaxHeightImbalance = 1;
    private const int HeightStep = 1;
    private const int ShrinkFactor = 2;

    private sealed class Node
    {
        public Aabb Bounds;
        public Node? Parent;
        public Node? Left;
        public Node? Right;
        public int Height;
        public readonly IUObject? Item;

        public Node(Aabb bounds, IUObject item)
        {
            Bounds = bounds;
            Item = item;
        }

        public Node(Node left, Node right)
        {
            Left = left;
            Right = right;
            Height = HeightStep + Math.Max(left.Height, right.Height);
            Bounds = Aabb.Union(left.Bounds, right.Bounds);
        }

        public bool IsLeaf => Left is null;
    }

    private readonly int _fatMargin;
    private readonly IEqualityComparer<IUObject> _comparer;
    private readonly Dictionary<IUObject, Node> _leaves;
    private Node? _root;
    private int? _dimensions;

    public AabbTree(int fatMargin = DefaultFatMargin, IEqualityComparer<IUObject>? comparer = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(fatMargin);
        _fatMargin = fatMargin;
        _comparer = comparer ?? ReferenceEqualityComparer.Instance;
        _leaves = new Dictionary<IUObject, Node>(_comparer);
    }

    public int Count => _leaves.Count;

    public bool UpdateObjectBounds(IUObject gameObject, Aabb tightBounds)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(tightBounds);
        EnsureDimensions(tightBounds);

        if (_leaves.TryGetValue(gameObject, out var existingLeaf)
            && existingLeaf.Bounds.Contains(tightBounds)
            && !ShouldShrink(existingLeaf.Bounds, tightBounds))
        {
            return false;
        }

        var fatBounds = tightBounds.Fatten(_fatMargin);
        var leaf = PrepareLeaf(gameObject, existingLeaf, fatBounds);
        _dimensions ??= fatBounds.Dimensions;

        if (_root is null)
        {
            _root = leaf;
            return true;
        }

        InsertLeaf(_root, leaf);
        return true;
    }

    public bool RemoveObject(IUObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);

        if (!_leaves.Remove(gameObject, out var leaf))
        {
            return false;
        }

        DetachLeaf(leaf);
        if (_leaves.Count == 0)
        {
            _dimensions = null;
        }

        return true;
    }

    public bool ContainsObject(IUObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        return _leaves.ContainsKey(gameObject);
    }

    public IReadOnlyList<IUObject> FindIntersectingObjects(Aabb bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        EnsureDimensions(bounds);

        var results = new List<IUObject>();
        CollectIntersectingObjects(_root, bounds, results);
        return results;
    }

    private Node PrepareLeaf(IUObject gameObject, Node? existingLeaf, Aabb fatBounds)
    {
        if (existingLeaf is not null)
        {
            DetachLeaf(existingLeaf);
            existingLeaf.Bounds = fatBounds;
            existingLeaf.Height = 0;
            return existingLeaf;
        }

        var leaf = new Node(fatBounds, gameObject);
        _leaves[gameObject] = leaf;
        return leaf;
    }

    private void EnsureDimensions(Aabb bounds)
    {
        if (_dimensions is int expected && bounds.Dimensions != expected)
        {
            throw new ArgumentException(
                $"Aabb dimensionality {bounds.Dimensions} does not match tree dimensionality {expected}.",
                nameof(bounds));
        }
    }

    private bool ShouldShrink(Aabb existingBounds, Aabb tightBounds)
    {
        var expectedFatSideLengthSum = tightBounds.SideLengthSum + (long)_fatMargin * 2 * tightBounds.Dimensions;
        return existingBounds.SideLengthSum > expectedFatSideLengthSum * ShrinkFactor;
    }

    private static void CollectIntersectingObjects(Node? node, Aabb bounds, List<IUObject> results)
    {
        if (node is null || !node.Bounds.Intersects(bounds))
        {
            return;
        }

        if (node.IsLeaf)
        {
            results.Add(node.Item!);
            return;
        }

        CollectIntersectingObjects(node.Left, bounds, results);
        CollectIntersectingObjects(node.Right, bounds, results);
    }

    private void InsertLeaf(Node start, Node leaf)
    {
        var target = FindLeafForInsertion(start, leaf.Bounds);
        var oldParent = target.Parent;
        var newParent = new Node(target, leaf)
        {
            Parent = oldParent
        };
        target.Parent = newParent;
        leaf.Parent = newParent;

        ReplaceChild(oldParent, target, newParent);
        RebalanceUpwards(newParent);
    }

    private static Node FindLeafForInsertion(Node current, Aabb leafBounds)
    {
        if (current.IsLeaf)
        {
            return current;
        }

        var left = current.Left!;
        var right = current.Right!;
        var leftCost = Aabb.UnionSideLengthSum(left.Bounds, leafBounds) - left.Bounds.SideLengthSum;
        var rightCost = Aabb.UnionSideLengthSum(right.Bounds, leafBounds) - right.Bounds.SideLengthSum;
        var next = leftCost <= rightCost ? left : right;
        return FindLeafForInsertion(next, leafBounds);
    }

    private void DetachLeaf(Node leaf)
    {
        var parent = leaf.Parent;
        if (parent is null)
        {
            _root = null;
            return;
        }

        var grandParent = parent.Parent;
        var sibling = ReferenceEquals(parent.Left, leaf) ? parent.Right! : parent.Left!;

        parent.Left = null;
        parent.Right = null;
        parent.Parent = null;
        leaf.Parent = null;

        sibling.Parent = grandParent;
        ReplaceChild(grandParent, parent, sibling);
        RebalanceUpwards(grandParent);
    }

    private void ReplaceChild(Node? parent, Node oldChild, Node newChild)
    {
        if (parent is null)
        {
            _root = newChild;
            return;
        }

        if (ReferenceEquals(parent.Left, oldChild))
        {
            parent.Left = newChild;
            return;
        }

        parent.Right = newChild;
    }

    private void RebalanceUpwards(Node? current)
    {
        if (current is null)
        {
            return;
        }

        var updated = RebalanceSubtree(current);
        RebalanceUpwards(updated.Parent);
    }

    private Node RebalanceSubtree(Node node)
    {
        RecalculateBoundsAndHeight(node);
        var balance = node.Right!.Height - node.Left!.Height;
        return Math.Abs(balance) > MaxHeightImbalance
            ? RotateSubtreeUp(node, balance > MaxHeightImbalance)
            : node;
    }

    private Node RotateSubtreeUp(Node node, bool promoteRight)
    {
        var grandParent = node.Parent;
        var tall = promoteRight ? node.Right! : node.Left!;
        var shortChild = promoteRight ? node.Left! : node.Right!;
        var keepOnTall = tall.Left!.Height > tall.Right!.Height ? tall.Left : tall.Right;
        var moveToNode = ReferenceEquals(keepOnTall, tall.Left) ? tall.Right : tall.Left;

        tall.Parent = grandParent;
        ReplaceChild(grandParent, node, tall);

        node.Left = shortChild;
        node.Right = moveToNode;
        shortChild.Parent = node;
        moveToNode.Parent = node;

        tall.Left = node;
        tall.Right = keepOnTall;
        node.Parent = tall;
        keepOnTall.Parent = tall;

        RecalculateBoundsAndHeight(node);
        RecalculateBoundsAndHeight(tall);
        return tall;
    }

    private static void RecalculateBoundsAndHeight(Node node)
    {
        node.Height = HeightStep + Math.Max(node.Left!.Height, node.Right!.Height);
        node.Bounds = Aabb.Union(node.Left.Bounds, node.Right.Bounds);
    }
}
