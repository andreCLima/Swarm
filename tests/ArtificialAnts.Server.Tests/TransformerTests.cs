using System.Text.Json;
using ArtificialAnts.AI;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using ArtificialAnts.Training;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class TransformerTests
{
    private static readonly ExperimentConfig Config = ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "transformer.json")));
    private static readonly LifeConfig Life = Config.Life!;
    private static readonly PheromoneConfig Trails = Config.Pheromone!;
    private static readonly TransformerModel Model = Config.Transformer!;
    private static readonly SensorFrame Adult = new(0, 7, LifeStage.Adult, Life.MaxEnergy,
        false, false, true, null, null, null);

    [Fact]
    public void EqualKeysAverageValuesAndAddQueryResidual()
    {
        double[] context = new double[2], attention = new double[2];
        Attention.Pool([0, 1], [1, 2, 1, 4], [10000, 0], attention, context);
        Assert.Equal(new double[] { .5, .5 }, attention);
        Assert.Equal(new double[] { 10001, 3 }, context);
        Assert.Throws<ArgumentOutOfRangeException>(() => Embedding.Lookup([1], -1, 1));
    }

    [Fact]
    public void TrainingReproducesPublishedModelAndImprovesHeldOutLoss()
    {
        var source = Config with { SchemaVersion = 3, Transformer = null, Reward = null };
        var result = TransformerTrainer.Train(source, new SeededRandom(Model.TrainingSeed), 16, 200);
        Assert.Equal(48, result.TrainingCount);
        Assert.Equal(16, result.ValidationCount);
        Assert.True(result.FinalLoss < result.InitialLoss);
        Assert.Equal(1, result.Accuracy);
        Assert.Equal(Model.Weights.Length, result.Model.Weights.Length);
        for (int i = 0; i < Model.Weights.Length; i++)
            Assert.Equal(Model.Weights[i], result.Model.Weights[i], 9);
    }

    [Fact]
    public void RejectsMalformedModelsAndMissingExecutors()
    {
        foreach (var broken in new[] { Config with { Transformer = null }, Config with { SchemaVersion = 5 },
            Config with { Transformer = Model with { Weights = [1] } }, Config with { Reward = null } })
            Assert.Throws<JsonException>(() => ExperimentConfig.Parse(broken.CanonicalJson));
        Assert.Throws<ArgumentException>(() => new SimulationEngine(Config));
        Assert.Throws<ArgumentException>(() => new TransformerBrain(Model, Life, Trails)
            .Decide(Adult with { Energy = double.NaN }));
    }

    [Fact]
    public void PlannerRespectsPickupDistanceAndDisabledSensors()
    {
        var brain = new TransformerBrain(Model, Life, Trails);
        var food = Adult with { FoodId = 8, FoodDistance = Life.PickupRange };
        var distant = food with { AntId = 9, FoodDistance = Life.DetectionRange };
        var trail = Adult with { Trail = new(0, Trails.Threshold + 1, 0) };
        Assert.Equal(Goal.SeekFood, brain.ChooseGoal(food));
        Assert.Equal(Goal.SeekFood, brain.ChooseGoal(distant));
        Assert.Equal(Goal.FollowFoodTrail, brain.ChooseGoal(trail));
        Assert.Equal(new Intent(7, ActionKind.PickupFood, 8), brain.Decide(food));
        Assert.Equal(new Intent(9, ActionKind.ApproachFood, 8), brain.Decide(distant));
        Assert.Equal(ActionKind.Explore, ActionPlanner.Plan(Goal.FollowFoodTrail, trail, Life,
            Trails with { SensorsEnabled = false }).Action);
        Assert.Equal(ActionKind.Rest, ActionPlanner.Plan(Goal.SeekFood, food with { Energy = 0 }, Life, Trails).Action);
        Assert.Empty(brain.DecideBatch([]));
        Assert.Equal(new[] { brain.Decide(food), brain.Decide(distant) }, brain.DecideBatch([food, distant]));
    }

    [Fact]
    public void PublishedModelMatchesTeacherAcrossSensorCategories()
    {
        var brain = new TransformerBrain(Model, Life, Trails);
        var teacher = new RuleBasedBrain(Life, Trails);
        bool[] flags = [false, true];
        foreach (var stage in Enum.GetValues<LifeStage>())
        foreach (var energy in new[] { 0, Life.FeedBelow, Life.MaxEnergy })
        foreach (var home in flags)
        foreach (var stock in flags)
        foreach (var carrying in flags)
        foreach (var cue in new[] { "none", "near", "far", "trail" })
        {
            if (cue != "none" && (carrying || stage == LifeStage.Juvenile || energy == 0)) continue;
            var frame = Adult with
            {
                Stage = stage, Energy = energy, AtHome = home, NestHasFood = stock, CarryingFood = carrying,
                FoodId = cue is "near" or "far" ? 42 : null,
                FoodDistance = cue switch { "near" => Life.PickupRange, "far" => Life.DetectionRange, _ => null },
                Trail = cue == "trail" ? new(1 + Trails.Threshold, 0, 0) : null
            };
            Assert.Equal(teacher.Decide(frame), brain.Decide(frame));
        }
    }

    [Fact]
    public void TransformerSnapshotRestoresWeightsAndRecordsInferenceTime()
    {
        using var store = new HistoryStore(":memory:");
        using var runner = new ColonyRunner(Config, store);
        runner.StartTransformerExperiment();
        runner.Toggle();
        runner.Step();
        var view = runner.Read();
        Assert.True(view.Transformer);
        Assert.Equal(500, view.Frame.Decisions!.Value.Length);
        var branch = RecordedRun.Resume(store, view.RunId);
        Assert.Equal(Config.Hash, branch.Engine.Configuration.Hash);
        runner.Step();
        branch.Step();
        Assert.Equal(JsonSerializer.Serialize(runner.Read().Frame), JsonSerializer.Serialize(branch.Engine.Frame));
        Assert.Equal("Transformer-v1", store.Catalog().First().Brain);
        for (int i = 0; i < 8; i++) branch.Step();
        Assert.Contains(store.Samples(branch.Id, 9, 10), m => m.Name == "LLMInferenceTime" && m.Value >= 0);
    }
}
