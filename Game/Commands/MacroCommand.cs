public class MacroCommand : ICommand
{
    private readonly ICommand[] _commands;

    public MacroCommand(IEnumerable<ICommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands.ToArray();
    }

    public void Execute()
    {
        foreach (var command in _commands)
        {
            command.Execute();
        }
    }
}
