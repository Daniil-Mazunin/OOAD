namespace Game;

public class UpdateNeighborhoodCommand : ICommand
{
    private readonly IUObject _gameObject;
    private readonly INeighborhoodGrid _neighborhoodGrid;
    private readonly Action<IUObject>? _onBeforeUpdate;

    public UpdateNeighborhoodCommand(
        IUObject gameObject,
        INeighborhoodGrid neighborhoodGrid,
        Action<IUObject>? onBeforeUpdate = null)
    {
        ArgumentNullException.ThrowIfNull(gameObject);
        ArgumentNullException.ThrowIfNull(neighborhoodGrid);

        _gameObject = gameObject;
        _neighborhoodGrid = neighborhoodGrid;
        _onBeforeUpdate = onBeforeUpdate;
    }

    public void Execute()
    {
        _onBeforeUpdate?.Invoke(_gameObject);
        _neighborhoodGrid.Update(_gameObject);
    }
}
