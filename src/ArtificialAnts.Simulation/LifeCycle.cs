using System.Collections.Immutable;
using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed partial class SimulationEngine
{
    // Only a visited corner is remembered. The map search used by the editor is never consulted.
    private readonly Dictionary<long, List<Position>> trails = new();

    private Position ReturnTarget(World world, Ant ant)
    {
        var nest = world.Nest.Position;
        if (world.Map == null || CanMove(world, ant.Position, nest)) return nest;
        if (!trails.TryGetValue(ant.Id, out var path)) return nest;
        foreach (var point in path)
            if (CanMove(world, ant.Position, point)) return point;
        return nest;
    }

    private void RememberTurn(World world, Ant before, Ant after)
    {
        if (world.Map is not { } map || before.Position == after.Position) return;
        if (map.Clear(after.Position, world.Nest.Position))
        {
            trails.Remove(after.Id);
            return;
        }
        if (!trails.TryGetValue(after.Id, out var path))
            trails[after.Id] = path = new();
        // A straight, traversable shortcut replaces the visible tail of the path.
        while (path.Count > 1 && map.Clear(after.Position, path[^2])) path.RemoveAt(path.Count-1);
        if (path.Count == 0 || !map.Clear(after.Position, path[^1]))
        {
            var limit = after.Genetics is { } genes
                ? Math.Max(1, (int)Math.Round(Math.Sqrt(map.Width * map.Height) * genes[Trait.MemoryCapacity]))
                : map.Width * map.Height;
            if (path.Count >= limit) path.RemoveAt(0);
            path.Add(before.Position);
        }
    }

    private static double Distance(Position a, Position b) =>
        Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    private Ant Move(WorldFrame frame, Ant ant, Position? goal, TrailReadings? trail = null)
    {
        var seconds = duration / 1000d;
        var angle = goal is Position p
            ? Math.Atan2(p.Y - ant.Position.Y, p.X - ant.Position.X)
            : ExploreHeading(frame, ant, seconds, trail);
        var step = motion.Speed * seconds * frame.World.TerrainAt(ant.Position).Speed;
        if (ant.Genetics is { } genes) step *= genes[Trait.Speed];
        if (goal.HasValue) step = Math.Min(step, Distance(ant.Position, goal.Value));

        // Try progressively wider turns on both sides of the desired heading.
        for (int i = 0; i <= 12; i++)
        {
            var delta = ((i + 1) / 2) * (i % 2 == 0 ? -1 : 1) * Math.PI / 6;
            var heading = Math.IEEERemainder(angle + delta, Math.Tau);
            var target = Offset(ant.Position, heading, step);
            if (CanMove(frame.World, ant.Position, target))
                return ant with { Position = target, Rotation = heading };
        }
        return ant;
    }

    private bool Dies(Ant ant, long tick, LifeConfig life)
    {
        var survival = ant.Stage == LifeStage.Aged ? 1 - life.AgingRiskPerSecond : 1;
        if (ant.Energy == 0) survival *= 1 - life.StarvationRiskPerSecond;
        if (survival == 1) return false;
        var draw = random.Draw(RandomStream.EventRandom, tick, ant.Id, 1, 0);
        return (draw >> 11) / 9007199254740992d < 1 - Math.Pow(survival, duration / 1000d);
    }

    private WorldFrame AdvanceLife(WorldFrame before, long next, LifeConfig life)
    {
        var pending = PrepareLife(before, next, life);
        var food = before.World.Food.ToBuilder();
        Resolve(food, pending.Requests);
        return CompleteLife(pending, food.ToImmutable());
    }

    // Both colonies observe the same sources before any request is granted.
    private sealed record Pending(WorldFrame Before, long Next, LifeConfig Life, int Stock,
        ColonyTotals Totals, Ant[] Ants, Intent[] Decisions, ImmutableArray<LifeEvent>.Builder Events,
        List<Claim> Requests);

    private sealed record Claim(int Source, int Index, ulong Key, long Id)
    {
        public bool Granted { get; set; }
    }

    private static void Resolve(ImmutableArray<FoodSource>.Builder food, IEnumerable<Claim> requests)
    {
        foreach (var request in requests.OrderBy(r => r.Source).ThenBy(r => r.Key).ThenBy(r => r.Id))
        {
            var source = food[request.Source];
            if (source.Quantity == 0) continue;
            food[request.Source] = source with { Quantity = source.Quantity - 1 };
            request.Granted = true;
        }
    }

    private Pending PrepareLife(WorldFrame before, long next, LifeConfig life)
    {
        following = 0;
        var nest = before.World.Nest;
        var stock = nest.FoodStore;
        var totals = before.Totals;
        var food = before.World.Food;
        var ants = before.Ants.ToArray();
        var sensors = new SensorFrame[ants.Length];
        var plans = config.Hybrid == null ? null : before.Decisions?.ToDictionary(d => d.AntId, d => d.Plan);
        var targets = new int[ants.Length];
        var requests = new List<Claim>();
        var events = ImmutableArray.CreateBuilder<LifeEvent>();

        for (int i = 0; i < ants.Length; i++)
        {
            var a = ants[i];
            var atHome = Distance(a.Position, nest.Position) <= life.NestRange &&
                CanMove(before.World, a.Position, nest.Position);
            var searching = !a.CarryingFood && a.Stage != LifeStage.Juvenile && a.Energy > 0;
            int nearest = -1;
            double range = life.DetectionRange;
            if (a.Genetics is { } genes)
                range = Math.Clamp(range * genes[Trait.FoodPreference], life.PickupRange, life.DetectionRange);
            for (int j = 0; searching && j < food.Length; j++)
            {
                if (food[j].Quantity == 0) continue;
                var distance = Distance(a.Position, food[j].Position);
                if (distance > range || !CanMove(before.World, a.Position, food[j].Position)) continue;
                nearest = j;
                range = distance;
            }
            var trail = searching && nearest < 0 ? SenseTrail(before, a) : null;
            targets[i] = nearest;
            sensors[i] = new SensorFrame(before.Tick, a.Id, a.Stage, a.Energy, a.CarryingFood,
                atHome, nest.FoodStore > 0, nearest < 0 ? null : food[nearest].Id,
                nearest < 0 ? null : range, trail)
            {
                PreviousPlan = plans?.GetValueOrDefault(a.Id)
            };
        }

        var decisions = BatchBrain?.DecideBatch(sensors) ?? Array.ConvertAll(sensors, s => brain!.Decide(s));
        if (decisions.Length != ants.Length) throw new InvalidOperationException("Lote incompleto.");
        for (int i = 0; i < ants.Length; i++)
        {
            var a = ants[i];
            var nearest = targets[i];
            var range = sensors[i].FoodDistance;
            var atHome = sensors[i].AtHome;
            var trail = sensors[i].Trail;
            var intent = decisions[i];
            if (intent.AntId != a.Id || ((a.Stage == LifeStage.Juvenile || a.Energy <= 0) && intent.Action != ActionKind.Rest))
                throw new InvalidOperationException("Identidade ou ação inválida no lote.");
            var validTarget = nearest >= 0 && intent.TargetId == food[nearest].Id;
            switch (intent.Action)
            {
                case ActionKind.Rest:
                    break;
                case ActionKind.DropFood when a.CarryingFood && atHome:
                    ants[i] = a with
                    {
                        CarryingFood = false,
                        Genetics = a.Genetics is { } g ? g with { Deliveries = g.Deliveries + 1 } : null
                    };
                    stock = checked(stock + 1);
                    totals = totals with { Delivered = totals.Delivered + 1 };
                    events.Add(new(next, a.Id, "FoodDelivered"));
                    break;
                case ActionKind.ReturnHome:
                    ants[i] = Move(before, a, ReturnTarget(before.World, a));
                    break;
                case ActionKind.PickupFood when validTarget && range <= life.PickupRange:
                    requests.Add(new(nearest, i, random.Draw(RandomStream.FoodRandom, before.Tick, a.Id, 1, 0), a.Id));
                    break;
                case ActionKind.ApproachFood when validTarget:
                    ants[i] = Move(before, a, food[nearest].Position);
                    break;
                case ActionKind.FollowTrail when trail.HasValue:
                    ants[i] = Move(before, a, null, trail);
                    break;
                case ActionKind.Explore:
                    ants[i] = Move(before, a, null);
                    break;
                default:
                    throw new InvalidOperationException("Intenção incompatível com os sensores.");
            }
        }

        return new(before, next, life, stock, totals, ants, decisions, events, requests);
    }

    private WorldFrame CompleteLife(Pending step, ImmutableArray<FoodSource> food)
    {
        var (before, next, life, stock, totals, ants, decisions, events, requests) = step;
        var elapsed = ElapsedMs(next, duration);
        var evolution = before.Evolution;
        var nest = before.World.Nest;
        foreach (var request in requests.OrderBy(r => r.Source).ThenBy(r => r.Key).ThenBy(r => r.Id))
        {
            if (!request.Granted)
            {
                events.Add(new(next, ants[request.Index].Id, "PickupRejected"));
                continue;
            }
            var a = ants[request.Index];
            ants[request.Index] = a with { CarryingFood = true };
            totals = totals with { Collected = totals.Collected + 1 };
            events.Add(new(next, a.Id, "FoodCollected"));
        }

        bool Deposit(Ant ant, TrailKind kind, double amount)
        {
            if (field == null || !field.Deposit(kind, ant.Position, amount)) return false;
            events.Add(new LifeEvent(next, ant.Id, "PheromoneDeposited") { Channel = kind });
            return true;
        }
        var living = ImmutableArray.CreateBuilder<Ant>();
        for (int i = 0; i < ants.Length; i++)
        {
            var a = ants[i];
            var age = checked(a.AgeMs + duration);
            var rate = life.BasalCost;
            if (a.Position != before.Ants[i].Position)
                rate += life.MoveCost * before.World.TerrainAt(before.Ants[i].Position).Energy *
                    (a.Genetics == null ? 1 : a.Genetics[Trait.Speed] / a.Genetics[Trait.EnergyEfficiency]);
            if (before.Ants[i].CarryingFood) rate += life.CarryCost;
            if (config.Pheromone is { } p && a.Position != before.Ants[i].Position)
            {
                var carrying = before.Ants[i].CarryingFood;
                var kind = carrying ? TrailKind.FoodTrail : TrailKind.NestTrail;
                var amount = (carrying ? p.FoodPerSecond : p.NestPerSecond) * duration / 1000d;
                var sociality = a.Genetics?[Trait.Sociality] ?? 1;
                if (Deposit(a, kind, amount * sociality)) rate += p.DepositCost * sociality;
            }
            debits[a.Id] = Math.Min(a.Energy, rate * duration / 1000d);
            a = a with { AgeMs = age, Stage = life.StageAt(age),
                Energy = Math.Max(0, a.Energy - rate * duration / 1000d) };
            if (Dies(a, before.Tick, life))
            {
                trails.Remove(a.Id);
                if (config.Pheromone is { } danger)
                    Deposit(a, TrailKind.DangerTrail, danger.DangerAmount);
                totals = totals with { Deaths = totals.Deaths + 1,
                    Lost = totals.Lost + (a.CarryingFood ? 1 : 0) };
                events.Add(new(next, a.Id, "AntDied"));
                continue;
            }
            RememberTurn(before.World, before.Ants[i], a);
            living.Add(a);
        }

        // Feed the most depleted first, with a stable tie-break for scarce stock.
        var hungry = Enumerable.Range(0, living.Count)
            .Where(i => living[i].Energy <= life.FeedBelow &&
                Distance(living[i].Position, nest.Position) <= life.NestRange &&
                CanMove(before.World, living[i].Position, nest.Position))
            .OrderBy(i => living[i].Energy).ThenBy(i => living[i].Id);
        foreach (var i in hungry)
        {
            if (stock == 0) break;
            stock--;
            living[i] = living[i] with { Energy = Math.Min(life.MaxEnergy, living[i].Energy + life.MealEnergy) };
            totals = totals with { Consumed = totals.Consumed + 1 };
        }

        if (elapsed / life.BirthIntervalMs > before.ElapsedMs / life.BirthIntervalMs &&
            living.Count < config.Colony.NestCapacity && stock >= life.BirthCost &&
            living.Any(a => a.Stage == LifeStage.Adult && a.Energy > 0))
        {
            var id = config.Simulation.InitialPopulation + totals.Births + 1;
            var child = config.Evolution is { } options ? Offspring(living, next, id, options) : null;
            if (evolution == null || child != null)
            {
                stock -= life.BirthCost;
                living.Add(new(id, nest.Position, Unit(next, id, 1) * Math.Tau)
                    { Energy = life.MaxEnergy, Stage = life.StageAt(0), Genetics = child });
                totals = totals with { Births = totals.Births + 1, Consumed = totals.Consumed + life.BirthCost };
                events.Add(new(next, id, "AntBorn"));
                if (child != null && evolution != null)
                {
                    if (child.Generation > evolution.Generation)
                        events.Add(new LifeEvent(next, id, "GenerationStarted") { Detail = child.Generation.ToString() });
                    evolution = new(Math.Max(child.Generation, evolution.Generation),
                        evolution.MutationCount + child.Mutations);
                    events.Add(new LifeEvent(next, id, "GeneticInheritance")
                        { Detail = System.Text.Json.JsonSerializer.Serialize(child) });
                }
            }
        }

        if (evolution != null && totals.Deaths != before.Totals.Deaths)
        {
            var oldest = before.Ants.Min(a => a.Genetics!.Generation);
            var remaining = living.Count == 0 ? evolution.Generation + 1 : living.Min(a => a.Genetics!.Generation);
            for (int g = oldest; g < remaining; g++)
                events.Add(new LifeEvent(next, 0, "GenerationFinished") { Detail = g.ToString() });
        }

        var world = before.World with { Food = food, Nest = nest with { FoodStore = stock } };
        field?.Advance();
        return new(next, elapsed, world, living.ToImmutable())
        {
            Evolution = evolution,
            Totals = totals, Events = events.ToImmutable(), Pheromones = field?.Capture(following),
            Decisions = [.. decisions],
            Rewards = Rewards(before, events, config.Reward ?? new())
        };
    }
}
