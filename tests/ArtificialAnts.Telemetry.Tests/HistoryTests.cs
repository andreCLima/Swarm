using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using ArtificialAnts.Telemetry;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using Xunit;

namespace ArtificialAnts.Telemetry.Tests;

public class HistoryTests
{
    private static string Load(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,name));
    private static SimulationEngine Create() => new(ExperimentConfig.Parse(Load("trails.json")),
        map:MapDefinition.Parse(Load("double-bridge.json")));

    [Fact]
    public void ReopenAndResumeMatchesAllRemainingTicks()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".db");
        try
        {
            string parent;
            var expected = new List<byte[]>();
            byte[] end;
            using (var store = new HistoryStore(path))
            {
                var run = new RecordedRun(store,Create());
                parent = run.Id;
                for (int i=1;i<=1000;i++)
                {
                    run.Step();
                    if (i>400) expected.Add(JsonSerializer.SerializeToUtf8Bytes(run.LastBatch));
                }
                Assert.True(run.Upper+run.Lower > 0);
                end = run.Capture();
                run.Mark("SimulationFinished","finished");
            }
            using (var store = new HistoryStore(path))
            {
                var branch = RecordedRun.Resume(store,parent,450);
                Assert.NotEqual(parent,branch.Id);
                Assert.Equal(400,branch.Engine.Frame.Tick);
                Assert.Equal(1000,store.Load(parent).Tick);
                Assert.Equal(420,store.Visual(parent,427)!.Tick);
                foreach (var sample in expected)
                {
                    branch.Step();
                    Assert.Equal(sample,JsonSerializer.SerializeToUtf8Bytes(branch.LastBatch));
                }
                Assert.Equal(end,branch.Capture());
            }
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FailedBatchRollsBackEventsAndProgress()
    {
        using var store = new HistoryStore(":memory:");
        var run = new RecordedRun(store, Create());
        var crossing = new Crossing(1,"upper","east",0,1,100,.2,false);
        var before = JsonSerializer.Serialize(store.Details(run.Id));
        var registry = JsonSerializer.Serialize(store.Runs());
        var batch = new TickBatch(1,[new(1,1,"BridgeCrossed")],[crossing,crossing],[]);
        Assert.Throws<SqliteException>(() => store.Commit(run.Id,batch,null,null,"running"));
        Assert.Equal(before,JsonSerializer.Serialize(store.Details(run.Id)));
        Assert.Equal(registry,JsonSerializer.Serialize(store.Runs()));
    }

    [Fact]
    public void SparseObservationsAndBatchedStepsPreserveScientificState()
    {
        using var store = new HistoryStore(":memory:");
        var slow = new RecordedRun(store,Create());
        var fast = new RecordedRun(store,Create(),new RecordingOptions(500,20,100,250));
        for (int i=0;i<100;i++)
        {
            for (int j=0;j<10;j++)
            {
                slow.Step();
                _ = slow.Engine.Frame;
            }
            for (int j=0;j<10;j++) fast.Step();
            Assert.Equal(JsonSerializer.Serialize(slow.Engine.Frame), JsonSerializer.Serialize(fast.Engine.Frame));
        }
        Assert.Equal(slow.Upper,fast.Upper);
        Assert.Equal(slow.Lower,fast.Lower);
        Assert.Equal(900,store.Visual(fast.Id,995)!.Tick);
        Assert.Equal(980,store.Visual(slow.Id,995)!.Tick);
    }

    [Fact]
    public void RejectsCorruptPayloadBeforeStartingBranch()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".db");
        try
        {
            using var store = new HistoryStore(path);
            var run = new RecordedRun(store,Create());
            using var connection = new SqliteConnection("Data Source="+path+";Pooling=false");
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText="UPDATE SimulationSnapshot SET Payload=x'00'";
            cmd.ExecuteNonQuery();
            Assert.Throws<InvalidDataException>(() => RecordedRun.Resume(store,run.Id));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TurnBackIsNotACrossingAndCheckpointKeepsPartialCost()
    {
        var world = Create().Frame.World;
        var track = new Observation(world,100);
        WorldFrame At(int tick, int x) => new(tick,100*tick,world,[new Ant(7,new(x,380),0)]);
        TickBatch Move(int tick,int a,int b) => track.Observe(At(tick-1,a),At(tick,b),
            new Dictionary<long,double>{{7,.5}},new());
        Move(1,239,241);
        Assert.Empty(Move(2,241,239).Crossings);
        Move(3,239,241);
        track = new(world,100,track.Capture());
        var crossing = Assert.Single(Move(4,241,721).Crossings);
        Assert.Equal("upper",crossing.Bridge);
        Assert.Equal(1,crossing.Energy);
        Assert.Equal(200,crossing.DurationMs);
    }
}
