using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Simulation;

namespace ArtificialAnts.Runtime;

public sealed record PerformanceSample(double Seconds, long Ticks, double TicksPerSecond,
    double? SimulationMs, double EventsPerSecond, double? InferencesPerSecond, double? InferenceMs,
    double CpuPercent, double WorkingSetMiB, double? HostGpuPercent);

public sealed class StepCounts
{
    internal long Ticks, Events, Inferences, Batches;
    internal double SimulationMs, InferenceMs;

    public void Step(SimulationEngine engine)
    {
        var start = Stopwatch.GetTimestamp();
        engine.Step();
        SimulationMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Ticks++;
        Events += engine.Frame.Events.Length;
        if (engine.BatchBrain is TimedBrain brain)
        {
            InferenceMs += brain.Milliseconds;
            Inferences += engine.Frame.Decisions?.Length ?? 0;
            Batches++;
        }
    }
}

public sealed class PerformanceMeter : IDisposable
{
    private readonly GpuUsage gpu = new();
    private readonly Process process = Process.GetCurrentProcess();
    private TimeSpan cpu;
    private long start;

    public PerformanceMeter()
    {
        cpu = process.TotalProcessorTime;
        start = Stopwatch.GetTimestamp();
    }

    public PerformanceSample Sample(StepCounts counts)
    {
        long now = Stopwatch.GetTimestamp();
        double seconds = Math.Max(Stopwatch.GetElapsedTime(start, now).TotalSeconds, 1e-9);
        process.Refresh();
        var currentCpu = process.TotalProcessorTime;
        double percent = (currentCpu - cpu).TotalSeconds * 100 / seconds / Environment.ProcessorCount;
        cpu = currentCpu;
        start = now;
        return new(seconds, counts.Ticks, counts.Ticks / seconds,
            counts.Ticks == 0 ? null : counts.SimulationMs / counts.Ticks,
            counts.Events / seconds, counts.Batches == 0 ? null : counts.Inferences / seconds,
            counts.Batches == 0 ? null : counts.InferenceMs / counts.Batches,
            Math.Clamp(percent, 0, 100), process.WorkingSet64 / 1048576d, gpu.Read());
    }

    public void Dispose()
    {
        gpu.Dispose();
        process.Dispose();
    }
}

public sealed record BenchmarkResult(int Population, ulong Seed, string ConfigurationHash, string StateHash,
    int WarmupTicks, int FinalPopulation, PerformanceSample Metrics)
{
    public static BenchmarkResult Run(ExperimentConfig source, int population, int ticks)
    {
        if (population is < 1 or > 10000 || ticks is < 1 or > 100000)
            throw new ArgumentException("Use 1 a 10.000 formigas e 1 a 100.000 ticks.");
        if (source.Mix != null || source.Evolution != null)
            throw new ArgumentException("O teste de escala exige cenário sem grupos mistos ou evolução.");
        var config = ExperimentConfig.Parse((source with
        {
            Simulation = source.Simulation with { InitialPopulation = population },
            Colony = source.Colony with { NestCapacity = population }
        }).CanonicalJson);
        const int warmup = 20;
        var warm = EngineFactory.Create(config);
        for (int i = 0; i < warmup; i++) warm.Step();
        var engine = EngineFactory.Create(config);
        var counts = new StepCounts();
        using var meter = new PerformanceMeter();
        for (int i = 0; i < ticks; i++) counts.Step(engine);
        var sample = meter.Sample(counts);
        return new(population, config.Simulation.Seed, config.Hash,
            Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(engine.Frame))),
            warmup, engine.Frame.Ants.Length, sample);
    }
}
