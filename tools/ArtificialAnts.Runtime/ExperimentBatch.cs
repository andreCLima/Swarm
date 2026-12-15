using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;

namespace ArtificialAnts.Runtime;

public sealed record BatchRequest(string Name, string[] Scenarios, string[] Maps, string[] Seeds, int Ticks);

public sealed record TrialResult(string RunId, string Scenario, string Map, string MapHash, string Seed,
    string ConfigHash, string StateHash, int Initial, int Alive, long Collected, long Delivered,
    int Stock, double Energy, double Area, double Survival, double? Reward, double? Diversity,
    double Seconds, double? InferenceMs);

public sealed record BatchReport(string Id, string Name, BatchRequest Plan, DateTimeOffset Started,
    string CodeVersion, string Status, TrialResult[] Results, DateTimeOffset? Finished = null,
    string? Error = null, string? CurrentRun = null, int CurrentTick = 0)
{
    public int Total => Plan.Scenarios.Length * Plan.Maps.Length * Plan.Seeds.Length;

    public object[] Summary => Results.GroupBy(r => (r.Map, r.Scenario)).Select(g => (object)new
    {
        g.Key.Map, g.Key.Scenario, Count = g.Count(), Delivered = g.Average(r => r.Delivered),
        Min = g.Min(r => r.Delivered), Max = g.Max(r => r.Delivered),
        Collected = g.Average(r => r.Collected), Energy = g.Average(r => r.Energy),
        Survival = g.Average(r => r.Survival), Area = g.Average(r => r.Area)
    }).ToArray();
}

public sealed class ExperimentBatch
{
    public static readonly string[] Scenarios = ["exp-001", "exp-002", "exp-003", "transformer",
        "hybrid", "exp-004", "exp-005", "exp-005-control"];
    private readonly Dictionary<string, ExperimentConfig> configs = Scenarios.ToDictionary(key => key,
        key => ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, key + ".json"))));
    private readonly Dictionary<string, MapDefinition?> maps = new() { ["classic"] = null };

    public ExperimentBatch()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "maps"), "*.json").Order())
            maps.Add(Path.GetFileNameWithoutExtension(file), MapDefinition.Parse(File.ReadAllText(file)));
    }

    public object Options => new
    {
        maps = maps.Select(p => new { id = p.Key, name = p.Value?.Name ?? "Clássico" }),
        scenarios = configs.Select(p => new { id = p.Key, population = p.Value.Simulation.InitialPopulation })
    };

    public BatchReport Create(BatchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 80 || request.Name.Any(char.IsControl))
            throw new ArgumentException("Informe um nome de até 80 caracteres em uma linha.");
        if (request.Ticks is < 1 or > 100000)
            throw new ArgumentException("Use de 1 a 100.000 ticks por execução.");
        if (request.Scenarios is not { Length: > 0 } || request.Maps is not { Length: > 0 } ||
            request.Seeds is not { Length: > 0 } || (long)request.Scenarios.Length * request.Maps.Length * request.Seeds.Length > 100)
            throw new ArgumentException("Selecione cenários, mapas e sementes para 1 a 100 execuções.");
        if (request.Scenarios.Any(s => s == null || !configs.ContainsKey(s)) ||
            request.Maps.Any(m => m == null || !maps.ContainsKey(m)))
            throw new ArgumentException("Cenário ou mapa desconhecido.");
        var seeds = request.Seeds.Select(s => ulong.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var seed)
            ? seed.ToString(CultureInfo.InvariantCulture) : throw new ArgumentException("Use sementes inteiras de 0 a 18446744073709551615.")).ToArray();
        if (seeds.Distinct().Count() != seeds.Length || request.Maps.Distinct().Count() != request.Maps.Length ||
            request.Scenarios.Distinct().Count() != request.Scenarios.Length)
            throw new ArgumentException("Remova cenários, mapas ou sementes repetidos.");
        var plan = request with { Name = request.Name.Trim(), Seeds = seeds };
        return new(Guid.NewGuid().ToString("N"), plan.Name, plan, DateTimeOffset.UtcNow,
            typeof(SimulationEngine).Module.ModuleVersionId.ToString(), "running", []);
    }

    public void Execute(HistoryStore store, BatchReport report, Action<BatchReport> publish, CancellationToken token)
    {
        var plan = report.Plan;
        foreach (var map in plan.Maps)
        foreach (var seed in plan.Seeds)
        foreach (var scenario in plan.Scenarios)
        {
            token.ThrowIfCancellationRequested();
            var config = ExperimentConfig.Parse(configs[scenario].CanonicalJson, ulong.Parse(seed, CultureInfo.InvariantCulture));
            var engine = EngineFactory.Create(config, maps[map]);
            var run = new RecordedRun(store, engine, requestedTicks: plan.Ticks);
            try
            {
                report = report with { CurrentRun = run.Id, CurrentTick = 0 };
                publish(report);
                var result = Measure(run, scenario, seed, plan.Ticks, tick =>
                    publish(report with { CurrentTick = tick }), token);
                report = report with { Results = [.. report.Results, result], CurrentRun = null, CurrentTick = 0 };
                publish(report);
            }
            catch (OperationCanceledException)
            {
                run.Mark("SimulationStopped", "stopped");
                throw;
            }
            catch
            {
                store.MarkIncomplete(run.Id);
                throw;
            }
        }
    }

    private static TrialResult Measure(RecordedRun run, string scenario, string seed, int ticks,
        Action<int> progress, CancellationToken token)
    {
        var engine = run.Engine;
        var config = engine.Configuration;
        var world = engine.Frame.World;
        var cells = new bool[40 * 24];
        var visited = 0;
        void Observe()
        {
            foreach (var a in engine.Frame.Ants)
            {
                int x = Math.Clamp((int)(a.Position.X * 40 / world.Width), 0, 39);
                int y = Math.Clamp((int)(a.Position.Y * 24 / world.Height), 0, 23);
                int i = x + y * 40;
                if (!cells[i]) { cells[i] = true; visited++; }
            }
        }
        Observe();
        double inference = 0;
        var watch = Stopwatch.StartNew();
        for (int tick = 1; tick <= ticks; tick++)
        {
            token.ThrowIfCancellationRequested();
            run.Step();
            if (engine.BatchBrain is TimedBrain brain) inference += brain.Milliseconds;
            if (tick % 20 == 0) Observe();
            if (tick % 100 == 0) progress(tick);
        }
        watch.Stop();
        Observe();
        run.Mark("SimulationFinished", "finished");
        var f = engine.Frame;
        var metrics = run.CurrentMetrics();
        int initial = config.Simulation.InitialPopulation;
        return new(run.Id, scenario, world.Map?.Name ?? "Clássico", world.Map?.Hash ?? "classic-v1", seed,
            config.Hash, Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(f))),
            initial, f.Ants.Length, f.Totals.Collected, f.Totals.Delivered, f.World.Nest.FoodStore,
            metrics.Single(m => m.Name == "EnergyConsumption").Value, 100d * visited / cells.Length,
            100d * f.Ants.Count(a => a.Id <= initial) / initial,
            metrics.FirstOrDefault(m => m.Name == "RewardAverage")?.Value,
            metrics.FirstOrDefault(m => m.Name == "GeneticDiversity")?.Value,
            watch.Elapsed.TotalSeconds, engine.BatchBrain == null ? null : inference / ticks);
    }
}
