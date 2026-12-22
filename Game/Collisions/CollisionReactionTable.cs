using System.Collections.Immutable;

namespace Game;

public sealed class CollisionReactionTable(Action<IUObject, IUObject> defaultReaction) : ICollisionReactions
{
    private readonly Action<IUObject, IUObject> _defaultReaction =
        defaultReaction ?? throw new ArgumentNullException(nameof(defaultReaction));
    private ImmutableDictionary<ShapePair, Action<IUObject, IUObject>> _reactions =
        ImmutableDictionary<ShapePair, Action<IUObject, IUObject>>.Empty;

    public void RegisterReaction(string firstShape, string secondShape, Action<IUObject, IUObject> reaction)
    {
        var pair = new ShapePair(firstShape, secondShape);
        ArgumentNullException.ThrowIfNull(reaction);

        Action<IUObject, IUObject> reversed = (first, second) => reaction(second, first);
        var entries = new[] { KeyValuePair.Create(pair, reaction), KeyValuePair.Create(pair.Reverse(), reversed) }
            .DistinctBy(entry => entry.Key);

        ImmutableInterlocked.Update(ref _reactions, table => table.SetItems(entries));
    }

    public void React(string firstShape, string secondShape, IUObject first, IUObject second)
    {
        var pair = new ShapePair(firstShape, secondShape);
        Volatile.Read(ref _reactions).GetValueOrDefault(pair, _defaultReaction)(first, second);
    }
}
