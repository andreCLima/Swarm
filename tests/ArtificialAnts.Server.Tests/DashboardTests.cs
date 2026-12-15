using ArtificialAnts.Core;
using ArtificialAnts.Dashboard;
using ArtificialAnts.Storage;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class DashboardTests
{
    [Fact]
    public void ReadsCompleteSeriesWithoutDuplicatesOrFalseZero()
    {
        using var store = new HistoryStore(":memory:");
        var config = ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"trails.json")));
        using var runner = new ColonyRunner(config,store);
        runner.Toggle();
        var run = Assert.Single(store.Catalog());
        Assert.Equal(config.Pheromone!.SensorsEnabled ? 1 : 0,run.Sensors);
        var trajectory = new Trajectory(run.Id);
        trajectory.Update(store,0);
        Assert.Null(Assert.Single(trajectory.Series["CollectionEfficiency"]).Value);
        for (int i=0;i<400;i++) runner.Step();
        trajectory.Update(store,400);
        trajectory.Update(store,400);
        Assert.True(trajectory.Series.Values.Sum(s=>s.Count)>500);
        Assert.Equal(41,trajectory.Series["Population"].Count);
        // O avanço manual grava um quadro por passo, inclusive entre amostras.
        Assert.Equal(401,trajectory.Ticks.Count);
        Assert.Empty(store.Samples("missing",0,400));
    }

    [Fact]
    public void MovementAndDeathsUseOnlyRecordedFramesThroughCursor()
    {
        using var store = new HistoryStore(":memory:");
        WorldFrame frame = new(50,500,new(40,24,new(new(2,2),0),[],[]),
            [new(1,new(0,0),0),new(2,new(0,0),0)]);
        store.Start("a",null,frame,new(new(100,100),1,new(10,7,10)),"{}",[],[]);
        store.Commit("a",new(55,[new(55,1,"AntDied",null)],[],[]),null,null,"running");
        var trajectory = new Trajectory("a");
        trajectory.Update(store,55);
        store.Commit("a",new(70,[],[],[]),null,frame with { Tick=70, Ants=[new(2,new(39,23),0)] },"running");
        trajectory.Update(store,70);
        Assert.Equal(new long[]{50,70},trajectory.Ticks);
        Assert.Equal(0,Convert.FromBase64String(trajectory.Density(50,"movement").Heat)[^1]);
        Assert.True(Convert.FromBase64String(trajectory.Density(70,"movement").Heat)[^1]>0);
        Assert.Equal(255,Convert.FromBase64String(trajectory.Density(70,"AntDied").Heat)[2]);
        Assert.Equal(200d/960,trajectory.Series["Area"].Last().Value);
    }
}
