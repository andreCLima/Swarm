using ArtificialAnts.Core;
using System.Text.Json;
using Xunit;

namespace ArtificialAnts.Simulation.Tests;

public class MapTests
{
    private static MapDefinition Load(string name) => MapDefinition.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "maps", name + ".json")));

    [Theory]
    [InlineData("baseline")]
    [InlineData("forest")]
    [InlineData("canyon")]
    [InlineData("double-bridge")]
    [InlineData("maze")]
    [InlineData("scarcity")]
    [InlineData("islands")]
    public void AllSourcesReachable(string name)
    {
        var map = Load(name);
        Assert.All(MapAnalysis.Validate(map), distance => Assert.True(distance > 0));
        var engine = new SimulationEngine(new ExperimentConfig(new(0, 100), 1, new(100, 7, 100)), map: map);
        for (int i = 0; i < 150; i++) engine.Step();
        Assert.All(engine.Frame.Ants, a => Assert.True(map.Clear(a.Position, a.Position)));
    }

    [Fact]
    public void CannotCrossWaterAndClosingBothBridgesDisconnectsSource()
    {
        var map = Load("double-bridge");
        Assert.Equal(1000, Assert.Single(MapAnalysis.Validate(map)));
        Assert.False(map.Clear(map.Center(map.Nest), map.Center(map.Food[0].Cell)));
        var wall = new string('#', map.Width);
        var closed = map with { Rows = map.Rows.SetItem(4, wall).SetItem(12, wall) };
        Assert.Throws<JsonException>(() => MapAnalysis.Validate(closed));
    }

    [Fact]
    public void GeneratedWorldHasIndependentSeedAndGuaranteedPaths()
    {
        for (int i = 0; i < 20; i++)
        {
            var map = MapAnalysis.Generate(i, 8 + i, 6 + i);
            Assert.Equal(map.Hash, MapAnalysis.Generate(i, 8 + i, 6 + i).Hash);
            Assert.Equal(2, MapAnalysis.Validate(map).Length);
        }
        Assert.NotEqual(MapAnalysis.Generate(1, 24, 14).Rows.ToArray(), MapAnalysis.Generate(2, 24, 14).Rows.ToArray());
    }

    [Fact]
    public void CarriersCanRetraceABridgeWithoutUsingTheReferenceRoute()
    {
        var life = ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "exp-001.json")));
        var map = Load("double-bridge");
        var a = new SimulationEngine(life, map: map);
        var b = new SimulationEngine(life, map: map);
        for (int i = 0; i < 2000; i++)
        {
            a.Step();
            b.Step();
        }
        Assert.True(a.Frame.Totals.Delivered > 0);
        Assert.Equal(JsonSerializer.Serialize(a.Frame), JsonSerializer.Serialize(b.Frame));
    }

    [Fact]
    public void WallsRejectCornerCuttingAndInvalidTerrainRates()
    {
        var map = Load("baseline");
        var blocked = map with { Rows = map.Rows.SetItem(0, ".#" + map.Rows[0][2..]) };
        Assert.False(blocked.Clear(map.Center(new(0,0)), map.Center(new(1,1))));
        var invalid = map with { Rates = map.Rates.SetItem(0, new(0, 1)) };
        Assert.Throws<JsonException>(() => MapAnalysis.Validate(invalid));
    }

    [Fact]
    public void MudChangesStepAndEnergyCost()
    {
        var map = Load("baseline");
        var mud = map with { Rows = [.. map.Rows.Select(r => new string('m', map.Width))] };
        var life = ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "exp-001.json")));
        var dry = new SimulationEngine(life, map: map);
        var wet = new SimulationEngine(life, map: mud);
        var x = dry.Frame.Ants[0].Position.X;
        dry.Step();
        wet.Step();
        Assert.Equal((dry.Frame.Ants[0].Position.X - x) * .4, wet.Frame.Ants[0].Position.X - x, 8);
        Assert.True(wet.Frame.Ants[0].Energy < dry.Frame.Ants[0].Energy);
    }
}
