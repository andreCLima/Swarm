using ArtificialAnts.AI;
using ArtificialAnts.Core;
using ArtificialAnts.Simulation;

namespace ArtificialAnts.Runtime;

internal sealed class TimedBrain(IBatchBrain inner) : IBatchBrain
{
    public double Milliseconds { get; private set; }

    public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        var result = inner.DecideBatch(frames);
        Milliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return result;
    }
}

public static class EngineFactory
{
    public static IBatchBrain? Brain(ExperimentConfig config)
    {
        var neural = config.Neural is { } n ? new NeuralBrain(n, config.Life!, config.Pheromone!) : null;
        var planner = config.Transformer is { } t ? new TransformerBrain(t, config.Life!, config.Pheromone!) : null;
        IBatchBrain? brain = config switch
        {
            { Hybrid: { } hybrid } => new HybridBrain(planner!, neural!, hybrid),
            { Mix: { } mix } => new MixedBrain(mix, new(config.Life!, config.Pheromone!), neural!, planner!),
            { Transformer: not null } => planner,
            _ => neural
        };
        return brain == null ? null : new TimedBrain(brain);
    }

    public static SimulationEngine Create(ExperimentConfig config, MapDefinition? map = null) =>
        new(config, map: map, batchBrain: Brain(config));
}
