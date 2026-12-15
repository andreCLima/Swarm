using System.Text.Json;
using ArtificialAnts.AI;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class HybridTests
{
    private static ExperimentConfig Load(string file) =>
        ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)));

    private static readonly ExperimentConfig Hybrid = Load("hybrid.json");
    private static readonly ExperimentConfig Mixed = Load("exp-004.json");
    private static readonly SensorFrame Adult = new(0, 13, LifeStage.Adult, 100, false, false, true, null, null, null);

    [Fact]
    public void RejectsMissingModelsInvalidScheduleAndWrongPopulation()
    {
        foreach (var invalid in new[] { Hybrid with { Neural = null }, Hybrid with { Transformer = null },
            Hybrid with { Hybrid = new(0, 1) }, Hybrid with { Hybrid = new(1, -1) },
            Mixed with { Mix = new(350, 100, 49) }, Mixed with { Hybrid = Hybrid.Hybrid } })
            Assert.Throws<JsonException>(() => ExperimentConfig.Parse(invalid.CanonicalJson));
        Assert.Equal(Load("transformer.json").Transformer!.Weights.ToArray(), Hybrid.Transformer!.Weights.ToArray());
        Assert.Equal(Load("exp-003.json").Neural!.Weights.ToArray(), Hybrid.Neural!.Weights.ToArray());
    }

    [Fact]
    public void PlanningBiasChangesRankingButCannotAuthorizeInvalidActions()
    {
        var brain = EngineFactory.Brain(Hybrid with { Hybrid = new(20, 1000) })!;
        var held = Adult with { Tick = 19, PreviousPlan = new(0, ActionKind.ReturnHome) };
        var renewed = held with { Tick = 20 };
        var invalid = held with { PreviousPlan = new(0, ActionKind.ApproachFood) };
        Assert.Equal(ActionKind.ReturnHome, brain.DecideBatch([held])[0].Action);
        Assert.Equal(ActionKind.Explore, brain.DecideBatch([invalid])[0].Action);
        var next = brain.DecideBatch([renewed])[0];
        Assert.Equal(new StrategyPlan(20, ActionKind.Explore), next.Plan);
        Assert.Equal(ActionKind.Explore, next.Action);
        Assert.Equal(ActionKind.Rest, brain.DecideBatch([held with { Energy = 0 }])[0].Action);
        Assert.Empty(brain.DecideBatch([]));
    }

    [Fact]
    public void NeuralExecutorCanOverrideAnOldPlan()
    {
        var brain = EngineFactory.Brain(Hybrid with { Hybrid = new(20, .001f) })!;
        var frame = Adult with { Tick = 5, PreviousPlan = new(0, ActionKind.ReturnHome) };
        var intent = brain.DecideBatch([frame])[0];
        Assert.Equal(frame.PreviousPlan, intent.Plan);
        Assert.Equal(ActionKind.Explore, intent.Action);
    }

    [Fact]
    public void MixedPopulationKeepsControllerByIdAcrossBatchReordering()
    {
        var brain = EngineFactory.Brain(Mixed)!;
        long[] ids = [500, 351, 1, 450, 350, 451, 501];
        var frames = ids.Select(id => Adult with { AntId = id }).ToArray();
        var decisions = brain.DecideBatch(frames);
        Assert.Equal(ids, decisions.Select(d => d.AntId));
        Assert.Equal(new[] { ControllerKind.Transformer, ControllerKind.Neural, ControllerKind.Rules,
            ControllerKind.Neural, ControllerKind.Rules, ControllerKind.Transformer, ControllerKind.Rules },
            decisions.Select(d => d.Controller!.Value));
    }

    [Theory]
    [InlineData(true, "Hybrid-v1", "HybridInferenceTime")]
    [InlineData(false, "Mixed-v1", "MixedInferenceTime")]
    public void ResumingBetweenPlansPreservesDecisionsAndTelemetry(bool hybrid, string name, string metric)
    {
        using var store = new HistoryStore(":memory:");
        using var runner = new ColonyRunner(Hybrid, store);
        if (hybrid) runner.StartHybridExperiment();
        else runner.StartMixedExperiment();
        runner.Toggle();
        for (int i = 0; i < 7; i++) runner.Step();
        var view = runner.Read();
        Assert.Equal(hybrid, view.Hybrid);
        Assert.Equal(!hybrid, view.Mixed);
        var decisions = view.Frame.Decisions!.Value;
        if (hybrid) Assert.All(decisions, d => Assert.Equal(0L, d.Plan!.Value.Tick));
        else
        {
            Assert.Equal(350, decisions.Count(d => d.Controller == ControllerKind.Rules));
            Assert.Equal(100, decisions.Count(d => d.Controller == ControllerKind.Neural));
            Assert.Equal(50, decisions.Count(d => d.Controller == ControllerKind.Transformer));
        }
        var branch = RecordedRun.Resume(store, view.RunId);
        Assert.Equal(name, store.Catalog().First().Brain);
        for (int i = 7; i < 21; i++)
        {
            runner.Step();
            branch.Step();
            Assert.Equal(runner.Read().Frame.Decisions!.Value.ToArray(), branch.Engine.Frame.Decisions!.Value.ToArray());
        }
        Assert.Equal(JsonSerializer.Serialize(runner.Read().Frame), JsonSerializer.Serialize(branch.Engine.Frame));
        if (hybrid) Assert.All(branch.Engine.Frame.Decisions!.Value, d => Assert.Equal(20L, d.Plan!.Value.Tick));
        Assert.Contains(store.Samples(branch.Id, 9, 10), m => m.Name == metric && m.Value >= 0);
    }

    [Fact]
    public void RejectsMissingPlanWhenRestoringHybrid()
    {
        var engine = EngineFactory.Create(Hybrid);
        engine.Step();
        var state = engine.Capture();
        var broken = state with { Frame = state.Frame with { Decisions = null } };
        Assert.Throws<InvalidDataException>(() => SimulationEngine.Restore(broken, EngineFactory.Brain(Hybrid)));
    }
}
