using ArtificialAnts.Core;
using System.Text.Json;
using Xunit;

namespace ArtificialAnts.Simulation.Tests;

public class LifeTests
{
    private static readonly string Json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "exp-001.json"));
    private static readonly ExperimentConfig Scenario = ExperimentConfig.Parse(Json);

    [Fact]
    public void ContestedSourceNeverDistributesMoreThanItsStock()
    {
        var config = Scenario with {
            Simulation = new(200, 123, 100), Colony = new(0, 200),
            Life = Scenario.Life! with { PickupRange = 260, DetectionRange = 260 }
        };
        var engine = new SimulationEngine(config, new Motion(SpawnRadius: 0));
        var original = engine.Frame;
        engine.Step();
        var frame = engine.Frame;
        var expected = original.World.Food[2].Quantity;
        Assert.Equal(150, expected);
        Assert.Equal(200, frame.Decisions!.Value.Length);
        Assert.All(frame.Decisions.Value, intent => Assert.Equal(ActionKind.PickupFood, intent.Action));
        Assert.Equal(50, frame.Events.Count(e => e.Kind == "PickupRejected"));
        Assert.Equal(0, frame.World.Food[2].Quantity);
        Assert.Equal(expected, frame.Ants.Count(a => a.CarryingFood));
        Assert.Equal(expected, frame.Events.Count(e => e.Kind == "FoodCollected"));
        engine.Step();
        Assert.Equal(expected, engine.Frame.World.Nest.FoodStore);
    }

    [Fact]
    public void ReplaysLifeEventsAndResourcesWithIdenticalSeed()
    {
        var first = new SimulationEngine(Scenario);
        var second = new SimulationEngine(ExperimentConfig.Parse(Scenario.CanonicalJson));
        for (int tick = 0; tick < 1600; tick++)
        {
            first.Step();
            second.Step();
            Assert.Equal(first.Frame.Events.ToArray(), second.Frame.Events.ToArray());
        }
        Assert.Equal(JsonSerializer.Serialize(first.Frame), JsonSerializer.Serialize(second.Frame));
    }

    [Fact]
    public void CapacityAloneCannotPayForBirth()
    {
        var config = Scenario with {
            Colony = new(2, 200), Life = Scenario.Life! with { BirthIntervalMs = 100 }
        };
        var engine = new SimulationEngine(config);
        engine.Step();
        Assert.Equal(0, engine.Frame.Totals.Births);
        Assert.Equal(2, engine.Frame.World.Nest.FoodStore);
    }

    [Fact]
    public void PreservesFoodPopulationAndEnergyWhileForaging()
    {
        var engine = new SimulationEngine(Scenario);
        var start = engine.Frame;
        long Food(WorldFrame f) => f.World.Nest.FoodStore + f.World.Food.Sum(x => x.Quantity)
            + f.Ants.Count(a => a.CarryingFood) + f.Totals.Consumed + f.Totals.Lost;
        for (int i = 0; i < 2000; i++)
        {
            engine.Step();
            var f = engine.Frame;
            Assert.Equal(Food(start), Food(f));
            Assert.Equal(100 + f.Totals.Births - f.Totals.Deaths, f.Ants.Length);
            Assert.InRange(f.Ants.Length, 0, Scenario.Colony.NestCapacity);
            Assert.DoesNotContain(f.Ants, a => a.Energy < 0 || a.Energy > Scenario.Life!.MaxEnergy);
            Assert.Equal(f.Totals.Collected, f.Totals.Delivered + f.Totals.Lost + f.Ants.Count(a => a.CarryingFood));
        }
        Assert.True(engine.Frame.Totals.Delivered > 0);
        Assert.True(engine.Frame.Totals.Deaths > 0);
        Assert.True(engine.Frame.Totals.Births > 0);
        Assert.True(engine.Frame.Totals.Consumed > engine.Frame.Totals.Births * Scenario.Life!.BirthCost);
    }

    [Fact]
    public void StarvationWithoutFoodDoesNotResurrectColony()
    {
        var config = Scenario with {
            Colony = new(0, 100),
            Life = Scenario.Life! with { BasalCost = 2000, StarvationRiskPerSecond = 1 }
        };
        var engine = new SimulationEngine(config);
        engine.Step();
        Assert.Empty(engine.Frame.Ants);
        Assert.Equal(100, engine.Frame.Events.Count(e => e.Kind == "AntDied"));
        engine.Step();
        Assert.Empty(engine.Frame.Events);
        Assert.Empty(engine.Frame.Ants);
    }

    [Fact]
    public void BirthRequiresSpaceAndFoodAndStartsAtAgeZero()
    {
        var config = Scenario with {
            Simulation = new(1, 1, 100), Colony = new(6, 2),
            Life = Scenario.Life! with { BirthIntervalMs = 100 }
        };
        var engine = new SimulationEngine(config);
        engine.Step();
        Assert.Equal("AntBorn", Assert.Single(engine.Frame.Events).Kind);
        Assert.Equal(0, engine.Frame.Ants[1].AgeMs);
        Assert.Equal(LifeStage.Juvenile, engine.Frame.Ants[1].Stage);
        engine.Step();
        Assert.Equal(2, engine.Frame.Ants.Length);
        Assert.Equal(3, engine.Frame.World.Nest.FoodStore);
        Assert.Equal(100, engine.Frame.Ants[1].AgeMs);
    }

    [Fact]
    public void RejectsInvalidProbability() =>
        Assert.Throws<JsonException>(() => ExperimentConfig.Parse(Json.Replace("0.012", "1.2")));
}
