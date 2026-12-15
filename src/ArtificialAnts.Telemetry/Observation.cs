using ArtificialAnts.Core;

namespace ArtificialAnts.Telemetry;

public sealed record Passage(string Bridge, int From, long Start, double Energy);
public sealed record Counters(double Energy, long Upper, long Lower, Dictionary<long, Passage> Pending);

public sealed class Observation
{
    private readonly bool bridges;
    private readonly int duration;
    private readonly Dictionary<long, Passage> pending;
    private double energy;
    public long Upper { get; private set; }
    public long Lower { get; private set; }

    public Observation(World world, int duration, Counters? saved = null)
    {
        this.duration = duration;
        pending = saved == null ? new() : new(saved.Pending);
        energy = saved?.Energy ?? 0;
        Upper = saved?.Upper ?? 0;
        Lower = saved?.Lower ?? 0;
        // Only the two continuous passages of double-bridge.json have these bounds.
        bridges = world.Map is { Width:24, Height:14 } map &&
            Enumerable.Range(0,14).All(y => Enumerable.Range(6,12)
                .All(x => map.Open(new Cell(x,y)) == (y is 4 or 12)));
    }

    public Counters Capture() => new(energy, Upper, Lower,
        pending.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Value));

    private static int Bank(Position position) => position.X < 6 * MapDefinition.Size ? -1 :
        position.X >= 18 * MapDefinition.Size ? 1 : 0;

    public TickBatch Observe(WorldFrame before, WorldFrame after,
        IReadOnlyDictionary<long,double> debits, RecordingOptions options)
    {
        var events = new List<HistoryEvent>();
        var completed = new List<Crossing>();
        foreach (var e in after.Events)
        {
            if (e.Kind == "AntDied") pending.Remove(e.AntId);
            if (e.Kind != "PheromoneDeposited" || after.Tick % options.DepositEvery == 0)
                events.Add(new(e.Tick, e.AntId == 0 ? null : e.AntId, e.Kind, e.Detail ?? e.Channel?.ToString()));
        }
        foreach (var ant in before.Ants) energy += debits.GetValueOrDefault(ant.Id);
        if (bridges)
        {
            var old = before.Ants.ToDictionary(a => a.Id);
            foreach (var ant in after.Ants)
            {
                if (!old.TryGetValue(ant.Id, out var origin)) continue;
                var from = Bank(origin.Position);
                var to = Bank(ant.Position);
                if (from == to && from != 0) continue;
                if (from != 0)
                {
                    var x = (from == -1 ? 6 : 18) * MapDefinition.Size;
                    var t = (x-origin.Position.X)/(ant.Position.X-origin.Position.X);
                    var y = origin.Position.Y + t*(ant.Position.Y-origin.Position.Y);
                    pending[ant.Id] = new(y > after.World.Height/2 ? "upper" : "lower", from, before.Tick, 0);
                }
                if (!pending.TryGetValue(ant.Id, out var trip)) continue;
                var cost = trip.Energy + debits.GetValueOrDefault(ant.Id);
                if (to == 0)
                {
                    pending[ant.Id] = trip with { Energy = cost };
                    continue;
                }
                pending.Remove(ant.Id);
                if (to == trip.From) continue;
                if (trip.Bridge == "upper") Upper++; else Lower++;
                completed.Add(new(ant.Id, trip.Bridge, to > 0 ? "east" : "west", trip.Start,
                    after.Tick, checked((after.Tick-trip.Start)*duration), cost, ant.CarryingFood));
                events.Add(new(after.Tick, ant.Id, "BridgeCrossed", trip.Bridge));
            }
        }

        return new(after.Tick, [.. events], [.. completed],
            after.Tick % options.MetricsEvery == 0 ? Measure(after) : []);
    }

    public Metric[] Measure(WorldFrame f)
    {
        var totals = f.Totals;
        var measures = new List<Metric>
        {
            new("Population", f.Ants.Length, "ants"),
            new("Births", totals.Births, "ants"),
            new("Deaths", totals.Deaths, "ants"),
            new("FoodCollected", totals.Collected, "food"),
            new("FoodDelivered", totals.Delivered, "food"),
            new("FoodConsumption", totals.Consumed, "food"),
            new("FoodStored", f.World.Nest.FoodStore, "food"),
            new("FoodLost", totals.Lost, "food"),
            new("EnergyConsumption", energy, "energy"),
            new("CollectionEfficiency", energy == 0 ? 0 : totals.Delivered/energy, "food/energy",
                energy == 0 ? "ZeroDenominator" : "OK")
        };
        if (f.Evolution is { } evolution)
        {
            measures.Add(new("Generation", evolution.Generation, "generation"));
            measures.Add(new("MutationCount", evolution.MutationCount, "mutations"));
            if (f.Ants.Length > 0)
            {
                double diversity = 0;
                var traits = Enum.GetValues<Trait>();
                foreach (var trait in traits)
                {
                    double mean = f.Ants.Average(a => a.Genetics![trait]);
                    double variance = f.Ants.Average(a => Math.Pow(a.Genetics![trait] - mean, 2));
                    measures.Add(new("TraitMean." + trait, mean, "factor"));
                    measures.Add(new("TraitVariance." + trait, variance, "factor²"));
                    diversity += Math.Sqrt(variance);
                }
                measures.Add(new("GeneticDiversity", diversity / traits.Length, "factor"));
            }
        }
        if (f.Rewards is { Length: > 0 } rewards)
        {
            var mean = rewards.Average(r => r.Value);
            measures.Add(new("RewardAverage", mean, "reward/ant"));
            measures.Add(new("RewardVariance", rewards.Average(r => (r.Value - mean) * (r.Value - mean)), "reward²"));
        }
        if (f.Decisions is { } decisions)
        {
            Span<int> counts = stackalloc int[Enum.GetValues<ActionKind>().Length];
            counts.Clear();
            foreach (var decision in decisions) counts[(int)decision.Action]++;
            foreach (var action in Enum.GetValues<ActionKind>())
                measures.Add(new("Intent" + action, counts[(int)action], "ants"));
            measures.Add(new("PickupRejected", f.Events.Count(e => e.Kind == "PickupRejected"), "ants"));
        }
        if (!f.Ants.IsEmpty)
        {
            measures.Add(new("AverageEnergy", f.Ants.Average(a => a.Energy), "energy"));
            measures.Add(new("AverageAge", f.Ants.Average(a => a.AgeMs), "ms"));
        }
        if (f.Pheromones is { } p)
        {
            measures.Add(new("PheromoneDeposits", p.Deposits, "deposits"));
            measures.Add(new("PheromoneConcentration", p.Food+p.Nest+p.Danger, "amount"));
            measures.Add(new("Following", p.Following, "ants"));
        }
        if (bridges)
        {
            measures.Add(new("UpperCrossings", Upper, "crossings"));
            measures.Add(new("LowerCrossings", Lower, "crossings"));
        }
        return [.. measures];
    }
}
