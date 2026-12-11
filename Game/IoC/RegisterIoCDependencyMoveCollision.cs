namespace Game;

public class RegisterIoCDependencyMoveCollision : ICommand
{
    private readonly string[] _moveSteps;

    public RegisterIoCDependencyMoveCollision(params string[] baseMoveSteps)
    {
        ArgumentNullException.ThrowIfNull(baseMoveSteps);
        var steps = baseMoveSteps.Length == 0
            ? new List<string> { "Commands.Move" }
            : new List<string>(baseMoveSteps);

        AppendIfMissing(steps, "Commands.UpdateCollisionTree");
        AppendIfMissing(steps, "Commands.CheckCollisions");
        _moveSteps = steps.ToArray();
    }

    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Specs.Move",
            (object[] _) => _moveSteps).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.MoveStep",
            (object[] args) => Ioc.Resolve<ICommand>("Macro.Move", args)).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Macro.MoveStep",
            (object[] args) => Ioc.Resolve<ICommand>(
                "Commands.Macro",
                new object[] { new[] { (ICommand)args[0], (ICommand)args[1] } })).Execute();
    }

    private static void AppendIfMissing(List<string> steps, string step)
    {
        if (!steps.Contains(step))
        {
            steps.Add(step);
        }
    }
}
