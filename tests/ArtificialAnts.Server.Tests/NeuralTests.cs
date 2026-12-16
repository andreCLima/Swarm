using System.Text.Json;
using ArtificialAnts.AI;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using ArtificialAnts.Training;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class NeuralTests
{
    private const float ReferenceWeightTolerance = 1e-4f;

    private static readonly ExperimentConfig Config = ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "exp-003.json")));

    [Fact]
    public void DenseRowsUseIndependentBiasAndRelu()
    {
        var x = new Tensor(2, 2);
        x.Row(0)[0] = 2;
        x.Row(1)[1] = -3;
        var y = Network.Dense(x, [1, 2, 3], 1, true);
        Assert.Equal(5, y.Row(0)[0]);
        Assert.Equal(0, y.Row(1)[0]);
        Assert.Throws<ArgumentException>(() => Network.Dense(x, [1], 1, true));
    }

    [Fact]
    public void TrainingIsReproducibleAndReducesLoss()
    {
        var config = Config with { SchemaVersion = 3, Neural = null, Reward = null };
        TrainingResult Train() => OfflineTrainer.Train(config, new SeededRandom(config.Simulation.Seed), 24, 60);
        var result = Train();
        Assert.True(result.FinalLoss < result.InitialLoss);
        Assert.True(result.Accuracy >= .95);
        // No mesmo ambiente, o treino se repete bit a bit.
        Assert.Equal(result.Model.Weights.ToArray(), Train().Model.Weights.ToArray());
        // Os pesos de referência foram gerados no Windows. Em outro sistema, MathF.Exp
        // pode diferir no último bit, então a comparação usa a tolerância documentada no ADR-005.
        var expected = Config.Neural!.Weights;
        var actual = result.Model.Weights;
        Assert.Equal(expected.Length, actual.Length);
        var maxDifference = expected.Zip(actual, (e, a) => Math.Abs(e - a)).Max();
        Assert.True(maxDifference <= ReferenceWeightTolerance, $"Maior diferença: {maxDifference:E3}");
        Assert.Equal(Config.Hash, ExperimentConfig.Parse(Config.CanonicalJson).Hash);
    }

    [Fact]
    public void InvalidShapeOrMissingNeuralExecutorCannotFallBackToRules()
    {
        var broken = Config with { Neural = Config.Neural! with { Weights = [1] } };
        Assert.Throws<JsonException>(() => ExperimentConfig.Parse(broken.CanonicalJson));
        Assert.Throws<ArgumentException>(() => new SimulationEngine(Config));
        Assert.Throws<JsonException>(() => ExperimentConfig.Parse((Config with { Reward = null }).CanonicalJson));
        Assert.Throws<JsonException>(() => new RewardConfig(EnergyCost: -1).Validate());
    }

    [Fact]
    public void BatchMatchesIndividualDecisionsAndKeepsIdentity()
    {
        var brain = new NeuralBrain(Config.Neural!, Config.Life!, Config.Pheromone!);
        SensorFrame healthy = new(0, 41, LifeStage.Adult, 100, false, false, true, null, null, null);
        SensorFrame[] states = [healthy, healthy with { AntId = 7, Stage = LifeStage.Juvenile },
            healthy with { AntId = 50, FoodId = 2, FoodDistance = 0 },
            healthy with { AntId = 9, CarryingFood = true, AtHome = true }];
        var actions = brain.DecideBatch(states);
        Assert.Equal(states.Select(s => brain.Decide(s)), actions);
        Assert.Equal(ActionKind.Rest, actions[1].Action);
        Assert.Equal(new Intent(50, ActionKind.PickupFood, 2), actions[2]);
        Assert.Equal(ActionKind.DropFood, actions[3].Action);
        Assert.Empty(brain.DecideBatch([]));
        Assert.Throws<ArgumentException>(() => brain.Decide(healthy with { Energy = double.NaN }));
    }

    [Fact]
    public void NeuralSnapshotReplaysExactlyWithRewards()
    {
        using var store = new HistoryStore(":memory:");
        using var runner = new ColonyRunner(Config, store);
        runner.StartNeuralExperiment();
        runner.Toggle();
        runner.Step();
        var view = runner.Read();
        Assert.True(view.Neural);
        Assert.Equal(500, view.Frame.Decisions!.Value.Length);
        var branch = RecordedRun.Resume(store, view.RunId);
        runner.Step();
        branch.Step();
        var actual = branch.Engine.Frame;
        Assert.Equal(JsonSerializer.Serialize(runner.Read().Frame), JsonSerializer.Serialize(actual));
        Assert.Equal(500, actual.Rewards!.Value.Length);
        Assert.Equal("Neural-v1", store.Catalog().First().Brain);
        Assert.Equal(500, store.Catalog().First().Population);
        for (int i = 0; i < 8; i++) branch.Step();
        var metrics = store.Samples(branch.Id, 9, 10);
        Assert.Contains(metrics, m => m.Name == "RewardAverage" && m.Value != null);
        Assert.Contains(metrics, m => m.Name == "RewardVariance" && m.Value >= 0);
        Assert.Contains(metrics, m => m.Name == "NeuralInferenceTime" && m.Value >= 0);
    }

    private sealed class ContestBrain : IBatchBrain
    {
        public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames) =>
            frames.ToArray().Select(s => new Intent(s.AntId, ActionKind.PickupFood, s.FoodId)).ToArray();
    }

    private sealed class EmptyBrain : IBatchBrain
    {
        public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames) => [];
    }

    [Fact]
    public void IncompleteBatchCannotAdvanceTheWorld()
    {
        var engine = new SimulationEngine(Config, batchBrain: new EmptyBrain());
        Assert.Throws<InvalidOperationException>(engine.Step);
        Assert.Equal(0, engine.Frame.Tick);
    }

    [Fact]
    public void OnlySuccessfulCollectionsReceiveReward()
    {
        var config = Config with { Life = Config.Life! with { DetectionRange = 260, PickupRange = 260 } };
        var engine = new SimulationEngine(config, new Motion(SpawnRadius: 0), batchBrain: new ContestBrain());
        engine.Step();
        var rewards = engine.Frame.Rewards!.Value;
        Assert.Equal(150, rewards.Count(r => r.Value > 0));
        Assert.Equal(350, engine.Frame.Events.Count(e => e.Kind == "PickupRejected"));
        foreach (var r in rewards)
        {
            var picked = engine.Frame.Events.Any(e => e.AntId == r.AntId && e.Kind == "FoodCollected");
            Assert.Equal((picked ? 10 : 0) - .1 * engine.EnergyDebits[r.AntId], r.Value, 8);
        }
    }
}
