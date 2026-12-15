using ArtificialAnts.Core;
using System.Text.Json;
using Xunit;

namespace ArtificialAnts.Simulation.Tests;

public class PheromoneTests
{
    private static readonly ExperimentConfig Scenario = ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "trails.json")));
    private static readonly PheromoneConfig Settings = Scenario.Pheromone!;
    private static readonly World World = new SimulationEngine(Scenario).Frame.World;

    [Fact]
    public void DepositBecomesVisibleOnlyAfterCommitAndStaysInItsChannel()
    {
        var field = new PheromoneField(World, Settings with { DiffusionRate = 0, EvaporationRate = 0 }, 100);
        var p = World.Nest.Position;
        field.Deposit(TrailKind.FoodTrail, p, 2);
        field.Deposit(TrailKind.FoodTrail, p, 3);
        Assert.Equal(0, field.Detect(TrailKind.FoodTrail, p));
        field.Advance();
        Assert.Equal(5, field.Detect(TrailKind.FoodTrail, p));
        Assert.Equal(0, field.Detect(TrailKind.DangerTrail, p));
        Assert.Equal(0, field.Detect(TrailKind.NestTrail, p));
    }

    [Fact]
    public void DiffusionConservesMassAndCannotCrossSolidWall()
    {
        var map = MapAnalysis.Generate(2, 8, 6) with { Rows = [.. Enumerable.Repeat("...#....",6)] };
        var world = World with { Width=320, Height=240, Obstacles=[], Map=map };
        var field = new PheromoneField(world, Settings with { EvaporationRate=0, DiffusionRate=1 }, 1000);
        field.Deposit(TrailKind.NestTrail, new(110,110), 100);
        for (int i=0; i<100; i++) field.Advance();
        Assert.Equal(100, field.Capture(0).Nest, 8);
        Assert.True(field.Detect(TrailKind.NestTrail,new(10,10)) > 0);
        Assert.Equal(0, field.Detect(TrailKind.NestTrail,new(170,110)));
        Assert.False(field.Deposit(TrailKind.FoodTrail,new(130,110),10));
    }

    [Fact]
    public void EvaporationDependsOnSimulatedTime()
    {
        var field = new PheromoneField(World, Settings with { EvaporationRate=.5, DiffusionRate=0 }, 100);
        field.Deposit(TrailKind.DangerTrail, World.Nest.Position, 8);
        for (int i=0; i<20; i++) field.Advance();
        Assert.Equal(2, field.Detect(TrailKind.DangerTrail, World.Nest.Position), 9);
    }

    [Fact]
    public void ControlDepositsWithoutFollowingAndReplaysMatch()
    {
        var a = new SimulationEngine(Scenario);
        var b = new SimulationEngine(ExperimentConfig.Parse(Scenario.CanonicalJson));
        var control = new SimulationEngine(Scenario with { Pheromone = Settings with { SensorsEnabled = false } });
        long responses = 0;
        for (int i = 0; i < 600; i++)
        {
            a.Step(); b.Step(); control.Step();
            Assert.Equal(0, control.Frame.Pheromones!.Following);
            responses += a.Frame.Pheromones!.Following;
        }
        Assert.True(responses > 0);
        Assert.True(control.Frame.Pheromones!.Deposits > 0);
        Assert.Equal(JsonSerializer.Serialize(a.Frame), JsonSerializer.Serialize(b.Frame));
        Assert.NotEqual(a.Frame.Ants.ToArray(), control.Frame.Ants.ToArray());
    }

    [Fact]
    public void DeathMarksDangerAndEventsIdentifyChannel()
    {
        var config = Scenario with
        {
            Life = Scenario.Life! with { BasalCost = 2000, StarvationRiskPerSecond = 1 },
            Pheromone = Settings with { EvaporationRate = 0 }
        };
        var engine = new SimulationEngine(config);
        engine.Step();
        Assert.Equal(100, engine.Frame.Events.Count(e => e.Kind == "PheromoneDeposited" &&
            e.Channel == TrailKind.DangerTrail));
        Assert.Equal(100 * Settings.DangerAmount, engine.Frame.Pheromones!.Danger, 8);
    }

    [Fact]
    public void InvalidParametersAreRejected()
    {
        Assert.Throws<JsonException>(() => (Settings with { DiffusionRate = 1.2 }).Validate());
        Assert.Throws<JsonException>(() => (Settings with { CellSize = 13 }).Validate());
    }
}
