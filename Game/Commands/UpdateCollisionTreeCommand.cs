namespace Game;

public class UpdateCollisionTreeCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly ICollidable _collidable;
    private readonly ISpatialIndex _spatialIndex;

    public UpdateCollisionTreeCommand(
        IUObject gameObject,
        ICollidable collidable,
        ISpatialIndex spatialIndex)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(collidable);
        ArgumentNullException.ThrowIfNull(spatialIndex);

        _gameObject = gameObject;
        _collidable = collidable;
        _spatialIndex = spatialIndex;
    }

    public void Execute()
    {
        _spatialIndex.UpdateObjectBounds(_gameObject, _collidable.Bounds);
    }
}
