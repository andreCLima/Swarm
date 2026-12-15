using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed record EngineState(ExperimentConfig Config, Motion Motion, WorldFrame Frame,
    Dictionary<long, Position[]> Paths, double[]? Concentrations);

public sealed partial class SimulationEngine
{
    private readonly Dictionary<long,double> debits = new();
    public IReadOnlyDictionary<long,double> EnergyDebits => debits;
    public ExperimentConfig Configuration => config;

    public EngineState Capture() => new(config, motion, Frame,
        trails.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
        field?.CopyConcentrations());

    public static SimulationEngine Restore(EngineState state, IBatchBrain? batchBrain = null)
    {
        var frame = state.Frame;
        var config = ExperimentConfig.Parse(state.Config.CanonicalJson);
        ValidateGenetics(frame, config.Evolution);
        if (config.Hybrid is { } hybrid && frame.Tick > 0)
        {
            var ids = new HashSet<long>();
            if (frame.Decisions is not { } decisions || decisions.Any(d =>
                !ids.Add(d.AntId) || d.Plan is not { } plan || plan.Tick < 0 || plan.Tick >= frame.Tick ||
                frame.Tick - plan.Tick > hybrid.PlanningIntervalTicks ||
                plan.Objective is not (ActionKind.Rest or ActionKind.Explore or ActionKind.FollowTrail
                    or ActionKind.ReturnHome or ActionKind.ApproachFood)) ||
                frame.Ants.Any(a => !ids.Contains(a.Id) &&
                    !frame.Events.Any(e => e.Kind == "AntBorn" && e.AntId == a.Id)))
                throw new InvalidDataException("Plano híbrido ausente ou inválido no snapshot.");
        }
        var engine = new SimulationEngine(config, state.Motion, frame.World.Map, batchBrain);
        if (frame.Tick < 0 || frame.ElapsedMs != ElapsedMs(frame.Tick, config.Simulation.TickDurationMs) ||
            frame.World.Width != engine.Frame.World.Width || frame.World.Height != engine.Frame.World.Height ||
            frame.Ants.Length != config.Simulation.InitialPopulation + frame.Totals.Births - frame.Totals.Deaths ||
            (engine.field != null) != (frame.Pheromones != null) ||
            (engine.field != null) != (state.Concentrations != null))
            throw new InvalidDataException("Snapshot incompatível com a simulação.");
        if (engine.field != null && frame.Pheromones is { } heat)
        {
            engine.field.Restore(state.Concentrations!, heat.Deposits);
            if (engine.field.Capture(heat.Following) != heat)
                throw new InvalidDataException("A grade diverge do quadro salvo.");
        }
        foreach (var (id, path) in state.Paths) engine.trails.Add(id, [.. path]);
        engine.Frame = frame;
        return engine;
    }
}
