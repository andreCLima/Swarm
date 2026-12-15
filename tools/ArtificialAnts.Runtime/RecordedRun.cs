using System.Runtime.InteropServices;
using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using ArtificialAnts.Telemetry;

namespace ArtificialAnts.Runtime;

public sealed record Checkpoint(int Version, string Generator, string ConfigHash, string MapHash,
    EngineState State, Counters Counters, RecordingOptions Options);

public sealed class RecordedRun
{
    private const int Version = 1;
    private const string Generator = "sha256-counter-v1";
    private readonly HistoryStore store;
    private readonly Observation observation;
    private readonly RecordingOptions options;
    public SimulationEngine Engine { get; }
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public long SavedTick { get; private set; }
    public bool Failed { get; private set; }
    public TickBatch? LastBatch { get; private set; }
    public long Upper => observation.Upper;
    public long Lower => observation.Lower;
    internal Metric[] CurrentMetrics() => observation.Measure(Engine.Frame);

    public RecordedRun(HistoryStore store, SimulationEngine engine, RecordingOptions? options = null,
        string? parent = null, Counters? counters = null, long? requestedTicks = null)
    {
        this.store = store;
        this.options = options ?? new();
        this.options.Validate();
        Engine = engine;
        var frame = engine.Frame;
        observation = new(frame.World,engine.Configuration.Simulation.TickDurationMs,counters);
        var manifest = JsonSerializer.Serialize(new {
            Version, Generator, Code = typeof(SimulationEngine).Module.ModuleVersionId,
            Runtime = RuntimeInformation.FrameworkDescription, Platform = RuntimeInformation.OSDescription,
            Options = this.options, RequestedTicks = requestedTicks,
            Brain = engine.Configuration.Evolution is { } evolution
                ? evolution.TournamentSize == 1 ? "RandomParents-v1" : "Selection-v1"
                : engine.Configuration.Hybrid != null ? "Hybrid-v1"
                : engine.Configuration.Mix != null ? "Mixed-v1"
                : engine.Configuration.Transformer != null ? "Transformer-v1"
                : engine.Configuration.Neural != null ? "Neural-v1" :
                engine.Configuration.Life == null ? "RandomWalk" : "RuleBased-v1",
            Reward = engine.Configuration.Life == null ? null : engine.Configuration.Reward ?? new RewardConfig()
        });
        store.Start(Id,parent,frame,engine.Configuration,manifest,Capture(),observation.Measure(frame));
        SavedTick = frame.Tick;
    }

    public byte[] Capture() => JsonSerializer.SerializeToUtf8Bytes(new Checkpoint(Version,Generator,
        Engine.Configuration.Hash, Engine.Frame.World.Map?.Hash ?? "classic-v1",
        Engine.Capture(),observation.Capture(),options));

    public static RecordedRun Resume(HistoryStore store, string parent, long at = long.MaxValue, long? requestedTicks = null)
    {
        var entry = store.Load(parent,at);
        var data = JsonSerializer.Deserialize<Checkpoint>(entry.Bytes)
            ?? throw new InvalidDataException("Snapshot vazio.");
        if (data.Version != Version || data.Generator != Generator || data.State.Frame.Tick != entry.Tick ||
            data.State.Config.Hash != data.ConfigHash ||
            (data.State.Frame.World.Map?.Hash ?? "classic-v1") != data.MapHash)
            throw new InvalidDataException("Versão ou identidade do snapshot incompatível.");
        var engine = SimulationEngine.Restore(data.State, EngineFactory.Brain(data.State.Config));
        return new(store,engine,data.Options,parent,data.Counters,requestedTicks);
    }

    public void Step(bool paused = false) => Step(paused, null);

    public void Step(bool paused, StepCounts? counts)
    {
        if (Failed) throw new InvalidOperationException("A gravação foi interrompida.");
        var before = Engine.Frame;
        if (counts == null) Engine.Step();
        else counts.Step(Engine);
        var after = Engine.Frame;
        LastBatch = observation.Observe(before,after,Engine.EnergyDebits,options);
        if (Engine.BatchBrain is TimedBrain timer && LastBatch.Metrics.Length > 0)
            LastBatch = LastBatch with { Metrics = [.. LastBatch.Metrics,
                new(Engine.Configuration.Hybrid != null ? "HybridInferenceTime" :
                    Engine.Configuration.Mix != null ? "MixedInferenceTime" :
                    Engine.Configuration.Transformer != null ? "LLMInferenceTime" : "NeuralInferenceTime", timer.Milliseconds, "ms/batch")] };
        Write(LastBatch,paused || after.Tick % options.SnapshotEvery == 0,
            paused || after.Tick % options.VisualEvery == 0,paused ? "paused" : "running");
    }

    public void Mark(string kind, string status, bool save = true)
    {
        if (Failed) return;
        var frame = Engine.Frame;
        Write(new(frame.Tick,[new(frame.Tick,null,kind)],[],save ? observation.Measure(frame) : []),
            save,save,status);
    }

    private void Write(TickBatch batch, bool snapshot, bool visual, string status)
    {
        try
        {
            store.Commit(Id,batch,snapshot ? Capture() : null,visual ? Engine.Frame : null,status);
            if (snapshot) SavedTick = batch.Tick;
        }
        catch
        {
            Failed = true;
            try { store.MarkIncomplete(Id); }
            catch { /* Preserve the original storage exception. */ }
            throw;
        }
    }
}
