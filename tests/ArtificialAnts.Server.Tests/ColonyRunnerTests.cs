using ArtificialAnts.Core;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class ColonyRunnerTests
{
    [Fact]
    public void ScaleExperimentStartsWithFiveHundredDecisionsAndKeepsMap()
    {
        using var runner = Create();
        var map = ArtificialAnts.Simulation.MapAnalysis.Generate(42, 24, 14);
        runner.Apply(map);
        runner.StartScaleExperiment();
        runner.Toggle();
        runner.Step();
        var frame = runner.Read().Frame;
        Assert.Equal(map.Hash, frame.World.Map?.Hash);
        Assert.Equal(500, frame.Ants.Length);
        Assert.Equal(500, frame.Decisions!.Value.Select(d => d.AntId).Distinct().Count());
        Assert.True(frame.Pheromones!.SensorsEnabled);
    }

    private static ColonyRunner Create() =>
        new(new ExperimentConfig(new(100, 100), 1, new(10, 7, 10)));

    [Fact]
    public void RestartKeepsSelectedMapAndRejectsInvalidReplacement()
    {
        using var runner = Create();
        var map = ArtificialAnts.Simulation.MapAnalysis.Generate(42, 24, 14);
        runner.Apply(map);
        runner.Toggle();
        runner.Step();
        Assert.Throws<System.Text.Json.JsonException>(() => runner.Apply(map with { Food = [] }));
        Assert.Equal(1, runner.Read().Frame.Tick);
        runner.Restart();
        Assert.Equal(map.Hash, runner.Read().Frame.World.Map?.Hash);
        Assert.Equal(0, runner.Read().Frame.Tick);
        runner.Apply(null);
        Assert.Null(runner.Read().Frame.World.Map);
    }

    [Fact]
    public void ControlKeepsMapAndSeedAndResetsField()
    {
        var config = ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"trails.json")));
        using var runner = new ColonyRunner(config);
        var map = ArtificialAnts.Simulation.MapAnalysis.Generate(42, 24, 14);
        runner.Apply(map);
        runner.Toggle();
        runner.Step();
        var first = runner.Read();
        Assert.True(first.Frame.Pheromones!.Deposits > 0);
        runner.RestartWithSensors(false);
        var reset = runner.Read();
        Assert.Equal(first.Seed, reset.Seed);
        Assert.Equal(map.Hash, reset.Frame.World.Map!.Hash);
        Assert.Equal(0, reset.Frame.Pheromones!.Deposits);
        Assert.False(reset.Frame.Pheromones.SensorsEnabled);
        runner.Toggle();
        runner.Step();
        Assert.Equal(first.Frame.Ants.ToArray(), runner.Read().Frame.Ants.ToArray());
        runner.Restart();
        Assert.False(runner.Read().Frame.Pheromones!.SensorsEnabled);
    }

    [Fact]
    public void PausedStepAndRestartReproduceTheSameFrame()
    {
        using var runner = Create();
        runner.Step();
        Assert.Equal(0, runner.Read().Frame.Tick);
        runner.Toggle();
        runner.Step();
        var first = runner.Read();
        Assert.Equal(1, first.Frame.Tick);
        runner.SetSpeed(10);
        runner.Restart();
        Assert.Equal(0, runner.Read().Frame.Tick);
        Assert.True(runner.Read().Paused);
        runner.Step();
        Assert.Equal(first.Frame.Ants.ToArray(), runner.Read().Frame.Ants.ToArray());
        Assert.Equal(10, runner.Read().Speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => runner.SetSpeed(0));
    }

    [Fact]
    public async Task AdvancesWithoutBrowserAndStopsOnPause()
    {
        using var runner = Create();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        runner.SetSpeed(5);
        await runner.StartAsync(timeout.Token);
        while (runner.Read().Frame.Tick == 0) await Task.Delay(10, timeout.Token);
        runner.Toggle();
        var tick = runner.Read().Frame.Tick;
        Assert.Equal(0, tick % 5);
        await Task.Delay(50, timeout.Token);
        Assert.Equal(tick, runner.Read().Frame.Tick);
        await runner.StopAsync(timeout.Token);
    }
}
