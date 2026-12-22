namespace Game;

internal readonly record struct ShapePair
{
    internal string First { get; }
    internal string Second { get; }

    public ShapePair(string first, string second)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(first);
        ArgumentException.ThrowIfNullOrWhiteSpace(second);
        First = first;
        Second = second;
    }

    public ShapePair Reverse() => new(Second, First);
}
