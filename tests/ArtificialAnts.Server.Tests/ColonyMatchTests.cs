using ArtificialAnts.Core;
using ArtificialAnts.Simulation;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class ColonyMatchTests
{
    private static readonly ExperimentConfig Rules = ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "exp-002.json")));

    private static ColonyMatch Duel(ulong seed, int units)
    {
        var settings = Rules with
        {
            Simulation = new(1, seed, 100), Colony = new(0, 1),
            Life = Rules.Life! with { DetectionRange = 140, PickupRange = 140 }
        };
        MapDefinition map = new(1, "Disputa", null, [.. Enumerable.Repeat(".........", 7)],
            new(2, 3), [new(new(4, 3), units)], [.. Enumerable.Repeat(new Terrain(1, 1), 5)]);
        return new(map, new(6, 3), settings, settings with { Simulation = new(1, seed+100, 100) });
    }

    [Fact]
    public void LastUnitIsAssignedOnceAndCanGoToEitherNest()
    {
        var winners = new HashSet<long>();
        for (ulong seed = 0; seed < 24; seed++)
        {
            var match = Duel(seed, 1);
            match.Step();
            Assert.Equal(1, match.Contested);
            Assert.Equal(1, match.Left.Totals.Collected + match.Right.Totals.Collected);
            Assert.Single(match.Left.Events.Concat(match.Right.Events), e => e.Kind == "PickupRejected");
            winners.Add(match.Left.Totals.Collected);
            match.Step();
            Assert.Equal(match.Left.Totals.Collected, match.Left.World.Nest.FoodStore);
            Assert.Equal(match.Right.Totals.Collected, match.Right.World.Nest.FoodStore);
            Assert.Equal(match.Left.World.Food, match.Right.World.Food);
            Assert.Equal(0, match.Left.World.Food[0].Quantity);
            Assert.NotEqual(match.Left.Pheromones!.Heat, match.Right.Pheromones!.Heat);
        }
        Assert.Equal(2, winners.Count);
    }

    [Fact]
    public void BothCanCollectWhenEnoughRemains()
    {
        var match = Duel(12, 2);
        match.Step();
        Assert.True(match.Left.Ants[0].CarryingFood);
        Assert.True(match.Right.Ants[0].CarryingFood);
    }
}
