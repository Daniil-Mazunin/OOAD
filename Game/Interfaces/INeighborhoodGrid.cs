namespace Game;

public interface INeighborhoodGrid
{
    IReadOnlyCollection<IUObject> GetCandidates(IUObject gameObject);
    void Update(IUObject gameObject);
    void Remove(IUObject gameObject);
}
