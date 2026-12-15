using ArtificialAnts.Core;
using Microsoft.Data.Sqlite;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace ArtificialAnts.Storage;

public sealed partial class HistoryStore : IDisposable
{
    private readonly SqliteConnection db;
    private readonly Lock gate = new();
    private SqliteTransaction? transaction;

    static HistoryStore() => SQLitePCL.Batteries_V2.Init();

    public static string DefaultPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName,"ArtificialAnts.sln"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? Environment.CurrentDirectory,"artifacts","swarm.db");
    }

    public HistoryStore(string file)
    {
        if (file != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        db = new(new SqliteConnectionStringBuilder { DataSource=file, Pooling=false, ForeignKeys=true }.ToString());
        db.Open();
        Exec("""
            PRAGMA journal_mode=WAL;
            PRAGMA synchronous=NORMAL;
            CREATE TABLE IF NOT EXISTS ExperimentBatch(
                Id TEXT PRIMARY KEY, Report TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS ExperimentRun(
                Id TEXT PRIMARY KEY, Parent TEXT REFERENCES ExperimentRun(Id), StartTick INTEGER,
                LastTick INTEGER, Status TEXT, Started TEXT, Seed TEXT, MapName TEXT, MapHash TEXT,
                ConfigHash TEXT, Configuration TEXT, Manifest TEXT);
            CREATE TABLE IF NOT EXISTS SimulationEvent(
                Run TEXT REFERENCES ExperimentRun(Id), Tick INTEGER, Ant INTEGER, Kind TEXT, Detail TEXT);
            CREATE INDEX IF NOT EXISTS EventTick ON SimulationEvent(Run,Tick);
            CREATE TABLE IF NOT EXISTS MetricSample(
                Run TEXT REFERENCES ExperimentRun(Id), Tick INTEGER, Name TEXT, Value REAL, Unit TEXT, Quality TEXT,
                Version INTEGER DEFAULT 1, PRIMARY KEY(Run,Tick,Name));
            CREATE TABLE IF NOT EXISTS BridgeCrossing(
                Run TEXT REFERENCES ExperimentRun(Id), Ant INTEGER, Bridge TEXT, Direction TEXT, StartTick INTEGER,
                EndTick INTEGER, DurationMs INTEGER, Energy REAL, Carrying INTEGER, PRIMARY KEY(Run,EndTick,Ant));
            CREATE TABLE IF NOT EXISTS SimulationSnapshot(
                Run TEXT REFERENCES ExperimentRun(Id), Tick INTEGER, Hash TEXT, Payload BLOB, PRIMARY KEY(Run,Tick));
            CREATE TABLE IF NOT EXISTS VisualFrame(
                Run TEXT REFERENCES ExperimentRun(Id), Tick INTEGER, Payload BLOB, PRIMARY KEY(Run,Tick));
            """);
    }

    private SqliteCommand Command(string sql, params object?[] args)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        for (var i=0;i<args.Length;i++) cmd.Parameters.AddWithValue("$"+i, args[i] ?? DBNull.Value);
        return cmd;
    }

    private int Exec(string sql, params object?[] args)
    {
        using var cmd = Command(sql,args);
        return cmd.ExecuteNonQuery();
    }

    private void Atomic(Action action)
    {
        lock (gate)
        {
            using var tx = db.BeginTransaction();
            transaction = tx;
            try { action(); tx.Commit(); }
            finally { transaction = null; }
        }
    }

    private static byte[] Pack(byte[] bytes)
    {
        using var buffer = new MemoryStream();
        using (var zip = new GZipStream(buffer, CompressionLevel.Fastest)) zip.Write(bytes);
        return buffer.ToArray();
    }

    private static byte[] Unpack(byte[] bytes)
    {
        using var zip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        zip.CopyTo(buffer);
        return buffer.ToArray();
    }

    public void Start(string id, string? parent, WorldFrame frame, ExperimentConfig config,
        string manifest, byte[] snapshot, Metric[] metrics)
    {
        Atomic(() =>
        {
            Exec("INSERT INTO ExperimentRun VALUES($0,$1,$2,$2,'running',$3,$4,$5,$6,$7,$8,$9)", id,
                parent, frame.Tick, DateTimeOffset.UtcNow.ToString("O"), config.Simulation.Seed.ToString(),
                frame.World.Map?.Name ?? "Clássico", frame.World.Map?.Hash ?? "classic-v1", config.Hash,
                config.CanonicalJson, manifest);
            List<HistoryEvent> started = [new(frame.Tick,null,parent == null ? "SimulationStarted" : "SimulationResumed",parent)];
            if (parent == null && frame.Evolution != null && frame.Tick == 0 && !frame.Ants.IsEmpty)
                started.Add(new(0,null,"GenerationStarted","0"));
            Write(id,new(frame.Tick,[.. started],[],metrics),
                snapshot,frame,"running");
        });
    }

    public void Commit(string id, TickBatch batch, byte[]? snapshot, WorldFrame? visual, string status) =>
        Atomic(() => Write(id,batch,snapshot,visual,status));

    private void Write(string id, TickBatch batch, byte[]? snapshot, WorldFrame? visual, string status)
    {
        foreach (var e in batch.Events)
            Exec("INSERT INTO SimulationEvent VALUES($0,$1,$2,$3,$4)",id,e.Tick,e.AntId,e.Kind,e.Detail);
        foreach (var c in batch.Crossings)
            Exec("INSERT INTO BridgeCrossing VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8)",
                id,c.AntId,c.Bridge,c.Direction,c.StartTick,c.EndTick,c.DurationMs,c.Energy,c.Carrying);
        foreach (var m in batch.Metrics)
            Exec("INSERT OR REPLACE INTO MetricSample VALUES($0,$1,$2,$3,$4,$5,1)",
                id,batch.Tick,m.Name,m.Value,m.Unit,m.Quality);
        if (snapshot != null)
        {
            var bytes = Pack(snapshot);
            Exec("INSERT OR REPLACE INTO SimulationSnapshot VALUES($0,$1,$2,$3)",
                id,batch.Tick,Convert.ToHexString(SHA256.HashData(bytes)),bytes);
        }
        if (visual != null)
            Exec("INSERT OR REPLACE INTO VisualFrame VALUES($0,$1,$2)",id,batch.Tick,
                Pack(JsonSerializer.SerializeToUtf8Bytes(visual)));
        if (Exec("UPDATE ExperimentRun SET LastTick=$1, Status=$2 WHERE Id=$0",id,batch.Tick,status)!=1)
            throw new InvalidDataException("Execução desconhecida.");
    }

    public (long Tick, byte[] Bytes) Load(string id, long at = long.MaxValue)
    {
        lock (gate)
        {
            using var cmd = Command("SELECT Tick,Hash,Payload FROM SimulationSnapshot WHERE Run=$0 AND Tick<=$1 ORDER BY Tick DESC LIMIT 1",id,at);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) throw new InvalidDataException("Não há snapshot até o tick solicitado.");
            var bytes = (byte[])reader[2];
            if (Convert.ToHexString(SHA256.HashData(bytes)) != reader.GetString(1))
                throw new InvalidDataException("Falha de integridade no snapshot.");
            return (reader.GetInt64(0),Unpack(bytes));
        }
    }

    public WorldFrame? Visual(string id, long at)
    {
        lock (gate)
        {
            using var cmd = Command("SELECT Payload FROM VisualFrame WHERE Run=$0 AND Tick<=$1 ORDER BY Tick DESC LIMIT 1",id,at);
            return cmd.ExecuteScalar() is byte[] bytes ? JsonSerializer.Deserialize<WorldFrame>(Unpack(bytes)) : null;
        }
    }

    private List<Dictionary<string,object?>> Rows(string sql, params object?[] args)
    {
        lock (gate)
        {
            using var cmd = Command(sql,args);
            using var reader = cmd.ExecuteReader();
            var rows = new List<Dictionary<string,object?>>();
            while (reader.Read())
            {
                var row = new Dictionary<string,object?>();
                for (int i=0;i<reader.FieldCount;i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader[i];
                rows.Add(row);
            }
            return rows;
        }
    }

    public void SaveBatch(string id, string report)
    {
        lock (gate) Exec("""
            INSERT INTO ExperimentBatch VALUES($0,$1)
            ON CONFLICT(Id) DO UPDATE SET Report=excluded.Report
            """, id, report);
    }

    public string? ReadBatch(string id)
    {
        lock (gate)
        {
            using var cmd = Command("SELECT Report FROM ExperimentBatch WHERE Id=$0", id);
            return cmd.ExecuteScalar() as string;
        }
    }

    public object BatchList() => Rows("""
        SELECT Id AS id,json_extract(Report,'$.Name') AS name,json_extract(Report,'$.Started') AS started
        FROM ExperimentBatch ORDER BY rowid DESC
        """);

    public object Runs() => Rows("SELECT * FROM ExperimentRun ORDER BY rowid DESC LIMIT 100");

    public object Details(string id, long from = 0, long to = long.MaxValue) => new
    {
        snapshots = Rows("SELECT Tick,Hash FROM SimulationSnapshot WHERE Run=$0 ORDER BY Tick DESC",id),
        events = Rows("SELECT Tick,Ant,Kind,Detail FROM SimulationEvent WHERE Run=$0 AND Tick BETWEEN $1 AND $2 ORDER BY Tick DESC,rowid DESC LIMIT 200",id,from,to),
        metrics = Rows("SELECT * FROM MetricSample WHERE Run=$0 AND Tick BETWEEN $1 AND $2 ORDER BY Tick DESC,Name LIMIT 500",id,from,to),
        crossings = Rows("SELECT * FROM BridgeCrossing WHERE Run=$0 AND EndTick BETWEEN $1 AND $2 ORDER BY EndTick DESC,Ant LIMIT 200",id,from,to),
        routes = Routes(id)
    };

    public object Routes(string id) => Rows("""
        SELECT Bridge, Direction, COUNT(*) AS Trips, AVG(DurationMs) AS MeanMs, AVG(Energy) AS MeanEnergy,
               SUM(Carrying) AS Loaded FROM BridgeCrossing WHERE Run=$0 GROUP BY Bridge,Direction
        """, id);

    public void MarkIncomplete(string id)
    {
        lock (gate) Exec("UPDATE ExperimentRun SET Status='incomplete' WHERE Id=$0",id);
    }

    public void Dispose() { lock (gate) db.Dispose(); }
}
