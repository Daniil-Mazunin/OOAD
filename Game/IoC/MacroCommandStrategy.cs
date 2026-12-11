public class CreateMacroCommandStrategy
{
    private readonly string spec;

    public CreateMacroCommandStrategy(string commandSpec)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandSpec);
        spec = commandSpec;
    }

    public ICommand Resolve(object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string[] commandsNames = Ioc.Resolve<string[]>(spec);
        var commands = commandsNames.Select(name => Ioc.Resolve<ICommand>(name, args)).ToArray();

        return Ioc.Resolve<ICommand>("Commands.Macro", new object[] { (object)commands });
    }
}
