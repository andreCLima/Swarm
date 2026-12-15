using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed class ColonyMatch
{
    private readonly SimulationEngine left;
    private readonly SimulationEngine right;
    public WorldFrame Left => left.Frame;
    public WorldFrame Right => right.Frame;
    private readonly bool avoid;
    public long Contested { get; private set; }

    public ColonyMatch(MapDefinition map, Cell otherNest, ExperimentConfig a, ExperimentConfig b,
        IBatchBrain? leftBrain = null, IBatchBrain? rightBrain = null, bool avoid = false)
    {
        if (map.Nest == otherNest || a.Life == null || b.Life == null ||
            a.Simulation.TickDurationMs != b.Simulation.TickDurationMs ||
            a.Simulation.Seed == b.Simulation.Seed)
            throw new ArgumentException("Use dois ninhos, ciclos de vida, relógios iguais e sementes distintas.");
        this.avoid = avoid;
        left = new(a, map: map, batchBrain: leftBrain);
        right = new(b, map: map with { Nest = otherNest }, batchBrain: rightBrain);
    }

    public void Step() => Contested += SimulationEngine.StepTogether(left, right, avoid);
}

public sealed partial class SimulationEngine
{
    private HashSet<Cell>? rivals;

    private static Cell Patch(Position position) =>
        new((int)(position.X / MapDefinition.Size), (int)(position.Y / MapDefinition.Size));

    private void ObserveRivals(WorldFrame other)
    {
        rivals ??= [];
        rivals.Clear();
        foreach (var ant in other.Ants) rivals.Add(Patch(ant.Position));
    }

    internal static int StepTogether(SimulationEngine left, SimulationEngine right, bool avoid)
    {
        var next = checked(left.Frame.Tick + 1);
        left.debits.Clear();
        right.debits.Clear();
        if (avoid)
        {
            left.ObserveRivals(right.Frame);
            right.ObserveRivals(left.Frame);
        }
        var a = left.PrepareLife(left.Frame, next, left.config.Life!);
        var b = right.PrepareLife(right.Frame, next, right.config.Life!);
        var food = left.Frame.World.Food.ToBuilder();
        // Each seat has its own random stream. The draw belongs to the ant, not the strategy.
        Resolve(food, a.Requests.Concat(b.Requests));
        var remaining = food.ToImmutable();
        left.Frame = left.CompleteLife(a, remaining);
        right.Frame = right.CompleteLife(b, remaining);
        return a.Requests.Count == 0 || b.Requests.Count == 0 ? 0 :
            a.Requests.Select(r => r.Source).Intersect(b.Requests.Select(r => r.Source)).Count();
    }
}
