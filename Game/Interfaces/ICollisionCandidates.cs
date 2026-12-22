using System.Collections.Immutable;

namespace Game;

public interface ICollisionCandidates
{
    ImmutableHashSet<IUObject> At(CollisionVector position, ulong reach = 0);
}
