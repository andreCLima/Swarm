using System.Collections.Immutable;
using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed record Motion(double Speed = 24, double TurnPerSecond = 3.6, double SpawnRadius = 115);

public sealed partial class SimulationEngine
{
    private readonly ExperimentConfig config;
    private readonly IRandomSource random;
    private readonly int duration;
    private readonly Motion motion;
    private readonly IBrain? brain;
    public IBatchBrain? BatchBrain { get; }
    public WorldFrame Frame { get; private set; }

    public SimulationEngine(ExperimentConfig config, Motion? motion = null, MapDefinition? map = null, IBatchBrain? batchBrain = null)
    {
        config.Evolution?.Validate();
        this.config = config;
        if ((config.Neural != null || config.Transformer != null) != (batchBrain != null))
            throw new ArgumentException("Modelo treinado e executor em lote devem ser fornecidos juntos.");
        BatchBrain = batchBrain;
        if (batchBrain == null && config.Life is { } life) brain = new RuleBasedBrain(life, config.Pheromone);
        this.motion = motion ?? new();
        duration = config.Simulation.TickDurationMs;
        random = new SeededRandom(config.Simulation.Seed);
        var world = new World(960, 560, new Nest(new(480, 280), config.Colony.InitialFood),
            [new(1, new(145, 410), 120), new(2, new(805, 395), 90), new(3, new(655, 100), 150)],
            [new(new(230, 150), 46), new(new(305, 350), 31),
             new(new(652, 325), 42), new(new(795, 185), 26), new(new(448, 458), 24)]);
        if (map != null)
        {
            MapAnalysis.Validate(map);
            if (map.Food.Sum(f => (long)f.Quantity) + config.Colony.InitialFood > int.MaxValue)
                throw new ArgumentException("A soma de alimentos excede o limite do estoque.");
            world = new World(map.Width * MapDefinition.Size, map.Height * MapDefinition.Size,
                new Nest(map.Center(map.Nest), config.Colony.InitialFood),
                map.Food.Select((f, i) => new FoodSource(i+1, map.Center(f.Cell), f.Quantity)).ToImmutableArray(),
                []) { Map = map };
        }
        var ants = ImmutableArray.CreateBuilder<Ant>(config.Simulation.InitialPopulation);
        for (int id = 1; id <= config.Simulation.InitialPopulation; id++)
        {
            var angle = Unit(0, id, 1) * Math.Tau;
            var radius = Math.Sqrt(Unit(0, id, 2)) * this.motion.SpawnRadius;
            if (map != null) radius = Math.Min(radius, MapDefinition.Size * .45);
            var position = Offset(world.Nest.Position, angle, radius);
            if (!CanMove(world, world.Nest.Position, position))
                throw new ArgumentOutOfRangeException(nameof(motion), "Área inicial inválida.");
            ants.Add(new(id, position, angle)
            {
                Genetics = config.Evolution is { } evolution ? Founder(id, evolution) : null,
                Stage = LifeStage.Adult,
                AgeMs = config.Life?.AdultMs ?? 0,
                Energy = config.Life?.MaxEnergy ?? 0
            });
        }
        if (config.Pheromone is { } settings)
            field = new PheromoneField(world, settings, duration);
        Frame = new(0, 0, world, ants.MoveToImmutable()) { Pheromones = field?.Capture(0),
            Evolution = config.Evolution == null ? null : new(0, 0) };
    }

    private double Unit(long tick, long id, uint purpose) =>
        (random.Draw(RandomStream.WorldRandom, tick, id, purpose, 0) >> 11) / 9007199254740992d;

    private static Position Offset(Position p, double angle, double distance) =>
        new(p.X + Math.Cos(angle) * distance, p.Y + Math.Sin(angle) * distance);

    public static long ElapsedMs(long tick, int durationMs) => checked(tick * durationMs);

    public void Step()
    {
        debits.Clear();
        var before = Frame;
        var next = checked(before.Tick + 1);
        if (config.Life is { } life)
        {
            Frame = AdvanceLife(before, next, life);
            return;
        }
        var seconds = duration / 1000d;
        var ants = ImmutableArray.CreateBuilder<Ant>(before.Ants.Length);
        foreach (var ant in before.Ants)
        {
            var turn = (2 * Unit(before.Tick, ant.Id, 3) - 1) * motion.TurnPerSecond * seconds;
            var angle = Math.IEEERemainder(ant.Rotation + turn, Math.Tau);
            var target = Offset(ant.Position, angle, motion.Speed * seconds * before.World.TerrainAt(ant.Position).Speed);
            ants.Add(CanMove(before.World, ant.Position, target)
                ? new(ant.Id, target, angle)
                : ant with { Rotation = Math.IEEERemainder(angle + Math.PI, Math.Tau) });
        }
        Frame = new(next, ElapsedMs(next, duration), before.World, ants.MoveToImmutable());
    }

    public static bool CanMove(World world, Position from, Position to)
    {
        bool Inside(Position p) => p.X >= 0 && p.X <= world.Width && p.Y >= 0 && p.Y <= world.Height;
        if (!Inside(from) || !Inside(to)) return false;
        if (world.Map is { } map && !map.Clear(from, to)) return false;
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var lengthSquared = dx * dx + dy * dy;
        foreach (var obstacle in world.Obstacles)
        {
            // Closest point on the entire segment prevents tunneling at high speed.
            var x = obstacle.Center.X - from.X;
            var y = obstacle.Center.Y - from.Y;
            var t = lengthSquared == 0 ? 0 : Math.Clamp((x * dx + y * dy) / lengthSquared, 0, 1);
            x -= t * dx;
            y -= t * dy;
            if (x * x + y * y <= obstacle.Radius * obstacle.Radius) return false;
        }
        return true;
    }
}
