namespace Game;

public interface ICollisionReactions
{
    void React(string firstShape, string secondShape, IUObject first, IUObject second);
}
