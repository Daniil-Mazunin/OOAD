namespace Game;

public readonly record struct MovementSegment
{
    public MovementSegment(Vector start, Vector end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);

        if (start.Length != 2 || end.Length != 2)
        {
            throw new ArgumentException("Movement segment vectors must be two-dimensional.");
        }

        Start = start;
        End = end;
    }

    public Vector Start { get; }
    public Vector End { get; }

    public int DeltaX => End[0] - Start[0];
    public int DeltaY => End[1] - Start[1];

    public Vector DeltaVector => new(new[] { DeltaX, DeltaY });
}
