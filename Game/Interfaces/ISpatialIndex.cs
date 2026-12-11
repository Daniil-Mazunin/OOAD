namespace Game;

public interface ISpatialIndex
{
    bool UpdateObjectBounds(IUObject gameObject, Aabb bounds);
    bool RemoveObject(IUObject gameObject);
    bool ContainsObject(IUObject gameObject);
    IReadOnlyList<IUObject> FindIntersectingObjects(Aabb bounds);
}
