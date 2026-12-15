using ArtificialAnts.Core;
using System.Text.Json;

namespace ArtificialAnts.Storage;

public sealed record RunSummary(string Id, string Map, string Hash, string Seed, long Last, int Sensors, long Start, string? Brain = null, int Population = 0);
public sealed record Sample(long Tick, string Name, double? Value);
public sealed record LocationEvent(long Tick, long Ant, string Kind);

public sealed partial class HistoryStore
{
    public List<RunSummary> Catalog()
    {
        lock (gate)
        {
            using var cmd = Command("""
                SELECT Id,MapName,MapHash,Seed,LastTick,
                    coalesce(json_extract(Configuration,'$.Pheromone.SensorsEnabled'),
                             json_extract(Configuration,'$.pheromone.sensorsEnabled'),-1),StartTick,CASE WHEN json_valid(Manifest) THEN json_extract(Manifest,'$.Brain') END,
                    coalesce(json_extract(Configuration,'$.Simulation.InitialPopulation'),0)
                FROM ExperimentRun ORDER BY rowid DESC
                """);
            using var r = cmd.ExecuteReader();
            List<RunSummary> result = [];
            while (r.Read()) result.Add(new(r.GetString(0),r.GetString(1),r.GetString(2),
                r.GetString(3),r.GetInt64(4),r.GetInt32(5),r.GetInt64(6),r.IsDBNull(7) ? null : r.GetString(7),r.GetInt32(8)));
            return result;
        }
    }

    public List<Sample> Samples(string run, long after, long through)
    {
        lock (gate)
        {
            using var cmd = Command("""
                SELECT Tick,Name,Value,Quality FROM MetricSample
                WHERE Run=$0 AND Tick>$1 AND Tick<=$2 ORDER BY Tick
                """, run, after, through);
            using var r = cmd.ExecuteReader();
            List<Sample> result = [];
            while (r.Read()) result.Add(new(r.GetInt64(0),r.GetString(1),
                r.GetString(3) == "OK" ? r.GetDouble(2) : null));
            return result;
        }
    }

    public List<LocationEvent> Locations(string run, long after, long through)
    {
        lock (gate)
        {
            using var cmd = Command("""
                SELECT Tick,Ant,Kind FROM SimulationEvent WHERE Run=$0 AND Tick>$1 AND Tick<=$2
                AND Ant IS NOT NULL AND Kind IN ('FoodCollected','FoodDelivered','AntDied','AntBorn')
                ORDER BY Tick
                """,run,after,through);
            using var r = cmd.ExecuteReader();
            List<LocationEvent> result = [];
            while (r.Read()) result.Add(new(r.GetInt64(0),r.GetInt64(1),r.GetString(2)));
            return result;
        }
    }

    public IEnumerable<WorldFrame> Frames(string run, long after, long through)
    {
        while (after < through)
        {
            List<byte[]> batch = [];
            lock (gate)
            {
                using var cmd = Command("""
                    SELECT Payload FROM VisualFrame WHERE Run=$0 AND Tick>$1 AND Tick<=$2 ORDER BY Tick LIMIT 32
                    """,run,after,through);
                using var r = cmd.ExecuteReader();
                while (r.Read()) batch.Add((byte[])r[0]);
            }
            // Descompactar fora da seção crítica para liberar o gravador.
            foreach (var bytes in batch)
            {
                var frame = JsonSerializer.Deserialize<WorldFrame>(Unpack(bytes))!;
                after = frame.Tick;
                yield return frame;
            }
            if (batch.Count < 32) yield break;
        }
    }
}
