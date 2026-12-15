using ArtificialAnts.Core;
using System.Collections.Immutable;

namespace ArtificialAnts.Simulation;

public sealed partial class SimulationEngine
{
    private ImmutableArray<AgentReward> Rewards(WorldFrame before,
        ImmutableArray<LifeEvent>.Builder events, RewardConfig config)
    {
        var outcome = new Dictionary<long, (double Value, bool Done)>();
        foreach (var e in events)
        {
            if (e.Kind is not ("FoodCollected" or "FoodDelivered" or "AntDied")) continue;
            var prior = outcome.GetValueOrDefault(e.AntId);
            var points = e.Kind switch
            {
                "FoodCollected" => config.Pickup,
                "FoodDelivered" => config.Delivery,
                _ => config.Death
            };
            outcome[e.AntId] = (prior.Value + points, prior.Done || e.Kind == "AntDied");
        }
        var result = ImmutableArray.CreateBuilder<AgentReward>(before.Ants.Length);
        foreach (var ant in before.Ants)
        {
            var (points, done) = outcome.GetValueOrDefault(ant.Id);
            result.Add(new(ant.Id, points - debits[ant.Id] * config.EnergyCost, done));
        }
        return result.MoveToImmutable();
    }
}
