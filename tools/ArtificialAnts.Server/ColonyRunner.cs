using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;

namespace ArtificialAnts.Server;

public sealed record ViewState(WorldFrame Frame, bool Paused, int Speed, string Seed)
{
    public string RunId { get; init; } = "";
    public long SavedTick { get; init; }
    public long Upper { get; init; }
    public long Lower { get; init; }
    public bool Failed { get; init; }
    public bool Hybrid { get; init; }
    public bool Mixed { get; init; }
    public bool Transformer { get; init; }
    public bool Neural { get; init; }
    public int TournamentSize { get; init; }
}

public sealed class ColonyRunner : BackgroundService
{
    private readonly Lock gate = new();
    private readonly HistoryStore store;
    private readonly bool owned;
    private readonly RecordingOptions options;
    private RecordedRun run;
    private SimulationEngine Engine => run.Engine;
    private ExperimentConfig Active => Engine.Configuration;
    private StepCounts counts = new();

    internal StepCounts TakeCounts()
    {
        lock (gate)
        {
            var previous = counts;
            counts = new();
            return previous;
        }
    }

    private bool paused;
    private int speed = 1;
    public LifeConfig? Life => Active.Life;
    private bool Extinct => Life != null && Engine.Frame.Ants.IsEmpty;

    public ColonyRunner(ExperimentConfig config, HistoryStore? history = null, RecordingOptions? options = null)
    {
        owned = history == null;
        store = history ?? new HistoryStore(":memory:");
        this.options = options ?? new();
        run = new RecordedRun(store,EngineFactory.Create(config),this.options);
    }

    private void Switch(RecordedRun replacement, bool pause)
    {
        if (!run.Failed && !Extinct) run.Mark("SimulationFinished","finished");
        run = replacement;
        paused = pause;
        if (paused) run.Mark("SimulationPaused","paused",false);
    }

    public void StartScaleExperiment() => StartExperiment("exp-002.json");
    public void StartHybridExperiment() => StartExperiment("hybrid.json");
    public void StartMixedExperiment() => StartExperiment("exp-004.json");
    public void StartTransformerExperiment() => StartExperiment("transformer.json");
    public void StartNeuralExperiment() => StartExperiment("exp-003.json");

    public void StartEvolution(bool selection) =>
        StartExperiment(selection ? "exp-005.json" : "exp-005-control.json");

    private void StartExperiment(string file)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));
        var config = ExperimentConfig.Parse(json);
        lock (gate) Switch(new(store,EngineFactory.Create(config,map:Engine.Frame.World.Map),options),false);
    }

    public void RestartWithSensors(bool enabled)
    {
        lock (gate)
        {
            if (Active.Pheromone is not { } p) return;
            var config = Active with { Pheromone = p with { SensorsEnabled = enabled } };
            Switch(new(store,EngineFactory.Create(config,map:Engine.Frame.World.Map),options),false);
        }
    }

    public void Apply(MapDefinition? map)
    {
        lock (gate) Switch(new(store,EngineFactory.Create(Active,map:map),options),false);
    }

    public void Resume(string id, long tick)
    {
        lock (gate) Switch(RecordedRun.Resume(store,id,tick),true);
    }

    public void Save()
    {
        lock (gate) run.Mark("SnapshotSaved",Extinct ? "finished" : paused ? "paused" : "running");
    }

    public ViewState Read()
    {
        lock (gate) return new(Engine.Frame,paused,speed,Active.Simulation.Seed.ToString())
        {
            TournamentSize=Active.Evolution?.TournamentSize ?? 0,
            Hybrid=Active.Hybrid != null, Mixed=Active.Mix != null,
            Transformer=Active.SchemaVersion == 6, Neural=Active.SchemaVersion is 4 or 5, RunId=run.Id, SavedTick=run.SavedTick, Upper=run.Upper, Lower=run.Lower, Failed=run.Failed
        };
    }

    public void Toggle()
    {
        lock (gate)
        {
            if (Extinct || run.Failed) return;
            paused = !paused;
            run.Mark(paused ? "SimulationPaused" : "SimulationContinued",paused ? "paused" : "running",paused);
        }
    }

    private void Advance()
    {
        if (Extinct || run.Failed) { paused=true; return; }
        run.Step(paused, counts);
        if (Extinct)
        {
            paused=true;
            run.Mark("SimulationFinished","finished");
        }
    }

    public void Step() { lock (gate) { if (paused) Advance(); } }
    public void Restart()
    {
        lock (gate) Switch(new(store,EngineFactory.Create(Active,map:Engine.Frame.World.Map),options),
            !Extinct && paused);
    }

    public void SetSpeed(int value)
    {
        if (value is not (1 or 2 or 5 or 10)) throw new ArgumentOutOfRangeException(nameof(value));
        lock (gate) speed = value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(Active.Simulation.TickDurationMs));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            lock (gate)
            {
                timer.Period = TimeSpan.FromMilliseconds(Active.Simulation.TickDurationMs);
                if (paused) continue;
                try
                {
                    for (int i=0;i<speed && !paused;i++) Advance();
                }
                catch (Exception error) when (run.Failed)
                {
                    paused = true;
                    Console.Error.WriteLine(error.Message);
                }
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        lock (gate) { if (!Extinct && !run.Failed) run.Mark("SimulationStopped","stopped"); }
    }

    public override void Dispose()
    {
        base.Dispose();
        if (owned) store.Dispose();
    }
}
