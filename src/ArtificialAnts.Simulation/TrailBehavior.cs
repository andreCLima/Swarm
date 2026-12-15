using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed partial class SimulationEngine
{
    private readonly PheromoneField? field;
    private int following;

    private TrailReadings? SenseTrail(WorldFrame frame, Ant ant)
    {
        if (field == null || config.Pheromone is not { SensorsEnabled: true } p)
            return null;

        double Signal(double offset)
        {
            var probe = Offset(ant.Position, ant.Rotation + offset, p.SensorDistance * (ant.Genetics?[Trait.SensorRange] ?? 1));
            if (!CanMove(frame.World, ant.Position, probe)) return 0;
            var food = field.Detect(TrailKind.FoodTrail, probe);
            var home = field.Detect(TrailKind.NestTrail, probe);
            var danger = field.Detect(TrailKind.DangerTrail, probe);
            if (ant.Genetics is { } genes)
                return food * genes[Trait.PheromoneSensitivity] / (1 + home + danger / genes[Trait.RiskTolerance]);
            return food / (1 + home + danger);
        }

        return new(Signal(p.SensorAngle), Signal(0), Signal(-p.SensorAngle));
    }

    private double ExploreHeading(WorldFrame frame, Ant ant, double seconds, TrailReadings? trail)
    {
        // Only redirect free exploration. Food, return trips and trail following take priority.
        if (trail == null && rivals != null)
        {
            var ahead = Offset(ant.Position, ant.Rotation, MapDefinition.Size / 2);
            if (rivals.Contains(Patch(ahead)) && Patch(ahead) != Patch(ant.Position))
                return ant.Rotation + Math.PI;
        }
        var freeTurn = (2 * Unit(frame.Tick, ant.Id, 3) - 1) * motion.TurnPerSecond * seconds;
        if (ant.Genetics is { } genes) freeTurn *= genes[Trait.Exploration];
        if (trail is not { } signal || config.Pheromone is not { } p)
            return ant.Rotation + freeTurn;

        following++;
        var best = signal.Best;
        var bias = (signal.Left - signal.Right) / best;
        var strength = best / (best + p.Threshold / (ant.Genetics?[Trait.Persistence] ?? 1));
        return ant.Rotation + freeTurn * (1 - strength) +
            Math.Clamp(bias * p.TurnPerSecond * seconds, -p.SensorAngle, p.SensorAngle);
    }
}
