using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Training;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using Microsoft.Extensions.Logging;

using var factory = LoggerFactory.Create(builder => builder.AddSimpleConsole(options => options.SingleLine = true));
var log = factory.CreateLogger("Ants");
int Usage()
{
    log.LogError("Uso: benchmark arquivo população ticks | train-transformer origem destino largura épocas | train origem destino largura épocas | validate arquivo | simulate arquivo --ticks N | resume ID --ticks N [--at N] | history [ID]. Opções: --db caminho, --seed N, --blind, --map arquivo, --snapshot-every N");
    return 2;
}

if (args.FirstOrDefault() == "benchmark")
{
    if (args.Length != 4 || !int.TryParse(args[2], out int population) ||
        !int.TryParse(args[3], out int steps)) return Usage();
    try
    {
        var source = ExperimentConfig.Parse(File.ReadAllText(args[1]));
        Console.WriteLine(JsonSerializer.Serialize(BenchmarkResult.Run(source, population, steps)));
        return 0;
    }
    catch (Exception e) when (e is ArgumentException or JsonException or IOException or UnauthorizedAccessException)
    {
        log.LogError("{Reason}", e.Message);
        return 1;
    }
}

if (args.FirstOrDefault() is "train" or "train-transformer")
{
    if (args.Length != 5 || !int.TryParse(args[3], out int width) || !int.TryParse(args[4], out int epochs))
        return Usage();
    try
    {
        var source = ExperimentConfig.Parse(File.ReadAllText(args[1]));
        var random = new SeededRandom(source.Simulation.Seed);
        var trained = source with { Evolution = null, Hybrid = null, Mix = null, Neural = null, Transformer = null, Reward = source.Reward ?? new() };
        (double InitialLoss, double FinalLoss, double Accuracy) result;
        if (args[0] == "train-transformer")
        {
            var t = TransformerTrainer.Train(source, random, width, epochs);
            trained = trained with { SchemaVersion = 6, Transformer = t.Model };
            result = (t.InitialLoss, t.FinalLoss, t.Accuracy);
            log.LogInformation("Estados distintos de treino {Train}, validação {Validation}", t.TrainingCount, t.ValidationCount);
        }
        else
        {
            var t = OfflineTrainer.Train(source, random, width, epochs);
            trained = trained with { SchemaVersion = 4, Neural = t.Model };
            result = (t.InitialLoss, t.FinalLoss, t.Accuracy);
        }
        var verified = ExperimentConfig.Parse(trained.CanonicalJson);
        log.LogInformation("Validação: perda {Before:F5} → {After:F5}, concordância {Accuracy:P2}",
            result.InitialLoss, result.FinalLoss, result.Accuracy);
        if (!(result.FinalLoss < result.InitialLoss) || result.Accuracy < .95)
        {
            log.LogError("Modelo abaixo do mínimo de 95% de concordância ou sem redução da perda.");
            return 1;
        }
        using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, verified, new JsonSerializerOptions { WriteIndented = true });
        log.LogInformation("Modelo exportado para {File}, SHA256={Hash}", args[2], verified.Hash);
        return 0;
    }
    catch (Exception e) when (e is ArgumentException or JsonException or IOException or UnauthorizedAccessException)
    {
        log.LogError("{Reason}", e.Message);
        return 1;
    }
}

if (args.Length == 0 || args[0] is not ("simulate" or "resume" or "history" or "validate")) return Usage();
var command = args[0];
var input = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : null;
if (command != "history" && input == null) return Usage();
var path = HistoryStore.DefaultPath();
int? ticks = null;
var every = 200;
long at = long.MaxValue;
ulong? seed = null;
var blind = false;
string? mapFile = null;
var seen = new HashSet<string>();
for (int i=input == null ? 1 : 2;i<args.Length;i++)
{
    var option = args[i];
    if (!seen.Add(option)) return Usage();
    if (option == "--blind" && command is "simulate" or "validate") { blind = true; continue; }
    if (++i == args.Length) return Usage();
    var value = args[i];
    switch (option)
    {
        case "--db" when command != "validate": path=value; break;
        case "--ticks" when command is "simulate" or "resume":
            if (!int.TryParse(value,out var n) || n<0) return Usage();
            ticks=n; break;
        case "--at" when command == "resume":
            if (!long.TryParse(value,out at) || at<0) return Usage();
            break;
        case "--snapshot-every" when command == "simulate":
            if (!int.TryParse(value,out every) || every<1) return Usage();
            break;
        case "--map" when command is "simulate" or "validate": mapFile=value; break;
        case "--seed" when command is "simulate" or "validate":
            if (!ulong.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out var s)) return Usage();
            seed=s; break;
        default: return Usage();
    }
}
if (command is "simulate" or "resume" && ticks == null) return Usage();

try
{
    if (command == "history")
    {
        using var reader = new HistoryStore(path);
        Console.WriteLine(JsonSerializer.Serialize(input == null ? reader.Runs() : reader.Details(input)));
        return 0;
    }
    SimulationEngine? engine = null;
    if (command != "resume")
    {
        var config = ExperimentConfig.Parse(File.ReadAllText(input!),seed);
        if (blind)
        {
            if (config.Pheromone == null) throw new ArgumentException("--blind exige um cenário com feromônios.");
            config = config with { Pheromone = config.Pheromone with { SensorsEnabled = false } };
        }
        var map = mapFile == null ? null : MapDefinition.Parse(File.ReadAllText(mapFile));
        if (map != null)
            log.LogInformation("Mapa={Name} SHA256={Hash} Distâncias={Routes}", map.Name, map.Hash,
                string.Join(", ",MapAnalysis.Validate(map)));
        if (seed.HasValue) log.LogInformation("Seed definida pela linha de comando: {Seed}",seed);
        log.LogInformation("Configuração válida. Seed={Seed} Population={Population} TickDurationMs={Tick} SHA256={Hash}",
            config.Simulation.Seed, config.Simulation.InitialPopulation, config.Simulation.TickDurationMs, config.Hash);
        if (command == "validate") return 0;
        engine = EngineFactory.Create(config,map:map);
    }
    using var store = new HistoryStore(path);
    var run = engine == null ? RecordedRun.Resume(store,input!,at,ticks)
        : new RecordedRun(store,engine,new RecordingOptions(SnapshotEvery:every),requestedTicks:ticks);
    log.LogInformation("RunId={Id} Início={Tick} SQLite={Path}",run.Id,run.Engine.Frame.Tick,path);
    var timer = System.Diagnostics.Stopwatch.StartNew();
    long decisions = 0;
    for (int i=0;i<ticks;i++)
    {
        run.Step();
        decisions += run.Engine.Frame.Decisions?.Length ?? 0;
    }
    timer.Stop();
    if (decisions > 0)
        log.LogInformation("{Brain} Decisões={Count} Segundos={Seconds:F3} Ticks/s={Rate:F2} (inclui SQLite)",
            run.Engine.Configuration.Hybrid != null ? "Hybrid-v1" :
            run.Engine.Configuration.Mix != null ? "Mixed-v1" :
            run.Engine.Configuration.Transformer != null ? "Transformer-v1" :
            run.Engine.Configuration.Neural == null ? "RuleBased-v1" : "Neural-v1", decisions, timer.Elapsed.TotalSeconds, ticks / timer.Elapsed.TotalSeconds);
    run.Mark("SimulationFinished","finished");
    var frame = run.Engine.Frame;
    if (frame.Evolution is { } evolution)
        log.LogInformation("Geração máxima={Generation} Mutações={Count} Diversidade={Diversity}",
            evolution.Generation, evolution.MutationCount,
            store.Samples(run.Id,frame.Tick - 1,frame.Tick).Find(m => m.Name == "GeneticDiversity")?.Value);
    var digest = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(frame));
    if (frame.Pheromones is { } trails)
        log.LogInformation("Sensores={Enabled} Depósitos={Deposits} Comida={Food:F2} Ninho={Nest:F2} Perigo={Danger:F2}",
            trails.SensorsEnabled,trails.Deposits,trails.Food,trails.Nest,trails.Danger);
    if (run.Engine.Configuration.Life != null)
        log.LogInformation("População={Population} Estoque={Stock} Totais={Totals}",
            frame.Ants.Length,frame.World.Nest.FoodStore,frame.Totals);
    log.LogInformation("Travessias superior={Upper} inferior={Lower}",run.Upper,run.Lower);
    log.LogInformation("Tick={Tick} TempoMs={Elapsed} Estado={Hash}",
        frame.Tick,frame.ElapsedMs,Convert.ToHexString(digest));
    return 0;
}
catch (Exception error) when (error is JsonException or IOException or InvalidDataException
    or UnauthorizedAccessException or ArgumentException or Microsoft.Data.Sqlite.SqliteException)
{
    log.LogError("Falha em {Command}. {Reason}",command,error.Message);
    return 1;
}
