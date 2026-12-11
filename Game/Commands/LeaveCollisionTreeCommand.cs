namespace Game;

public class LeaveCollisionTreeCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly ISpatialIndex _spatialIndex;

    public LeaveCollisionTreeCommand(IUObject gameObject, ISpatialIndex spatialIndex)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(spatialIndex);

        _gameObject = gameObject;
        _spatialIndex = spatialIndex;
    }

    public void Execute()
    {
        _spatialIndex.RemoveObject(_gameObject);
    }
}
