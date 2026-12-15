using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Storage;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class PerformanceTests
{
    private static ExperimentConfig Load(string name) => ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name + ".json")));

    [Fact]
    public void SamplingDoesNotChangeScientificStateOrPersistTimingInSnapshots()
    {
        var config = Load("hybrid");
        using var store = new HistoryStore(":memory:");
        var measured = new RecordedRun(store, EngineFactory.Create(config));
        var control = new RecordedRun(store, EngineFactory.Create(config));
        using var meter = new PerformanceMeter();
        var counts = new StepCounts();
        int events = 0;
        for (int i = 0; i < 12; i++)
        {
            measured.Step(false, counts);
            events += measured.Engine.Frame.Events.Length;
            control.Step();
        }
        var result = meter.Sample(counts);
        Assert.Equal(12, result.Ticks);
        Assert.Equal(6000d, result.InferencesPerSecond!.Value * result.Seconds, 6);
        Assert.Equal((double)events, result.EventsPerSecond * result.Seconds, 6);
        Assert.InRange(result.CpuPercent, 0, 100);
        if (result.HostGpuPercent.HasValue) Assert.InRange(result.HostGpuPercent.Value, 0, 100);
        Assert.True(result.WorkingSetMiB > 0);
        Assert.True(result.SimulationMs >= result.InferenceMs);
        Assert.Equal(control.Capture(), measured.Capture());
    }

    [Fact]
    public void IdleAndRuleBasedRunsHaveNoInferenceLatency()
    {
        using var meter = new PerformanceMeter();
        var idle = meter.Sample(new StepCounts());
        Assert.Equal(0, idle.TicksPerSecond);
        Assert.Null(idle.SimulationMs);
        var sample = BenchmarkResult.Run(Load("exp-002"), 1000, 3);
        Assert.Equal(1000, sample.FinalPopulation);
        Assert.Null(sample.Metrics.InferenceMs);
        Assert.Null(sample.Metrics.InferencesPerSecond);
    }

    [Fact]
    public void BenchmarkStartsFromOriginalSeedAfterWarmup()
    {
        var config = Load("hybrid");
        var result = BenchmarkResult.Run(config, 500, 4);
        var engine = EngineFactory.Create(config);
        for (int i = 0; i < 4; i++) engine.Step();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(engine.Frame);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), result.StateHash);
        Assert.Throws<ArgumentException>(() => BenchmarkResult.Run(config, 0, 1));
        Assert.Throws<ArgumentException>(() => BenchmarkResult.Run(config, 1, 0));
        Assert.Throws<ArgumentException>(() => BenchmarkResult.Run(Load("exp-004"), 500, 1));
    }
}
