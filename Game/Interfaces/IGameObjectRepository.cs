namespace Game;

public interface IGameObjectRepository
{
    IUObject Get(string id);
    void Add(string id, IUObject gameObject);
}
