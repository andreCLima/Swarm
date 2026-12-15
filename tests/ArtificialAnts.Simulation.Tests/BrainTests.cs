using ArtificialAnts.Core;
using Xunit;

namespace ArtificialAnts.Simulation.Tests;

public class BrainTests
{
    private static readonly ExperimentConfig Scenario = ExperimentConfig.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "trails.json")));
    private static readonly RuleBasedBrain Brain = new(Scenario.Life!, Scenario.Pheromone);
    private static readonly SensorFrame Forager = new(12, 8, LifeStage.Adult, 100,
        false, false, true, 3, 0, new(1, 0, 0));

    [Fact]
    public void LifeAndCargoOverrideVisibleFood()
    {
        Assert.Equal(ActionKind.Rest, Brain.Decide(Forager with { Stage = LifeStage.Juvenile }).Action);
        Assert.Equal(ActionKind.Rest, Brain.Decide(Forager with { Energy = 0 }).Action);
        var loaded = Forager with { CarryingFood = true, Energy = 1 };
        Assert.Equal(ActionKind.ReturnHome, Brain.Decide(loaded).Action);
        Assert.Equal(ActionKind.DropFood, Brain.Decide(loaded with { AtHome = true }).Action);
        var hungry = Forager with { Energy = Scenario.Life!.FeedBelow };
        Assert.Equal(ActionKind.ReturnHome, Brain.Decide(hungry).Action);
        Assert.Equal(ActionKind.PickupFood, Brain.Decide(hungry with { NestHasFood = false }).Action);
    }

    [Fact]
    public void DistinguishesMissingFoodFromContactAndRespectsSensorThresholds()
    {
        Assert.Equal(new Intent(8, ActionKind.PickupFood, 3), Brain.Decide(Forager));
        Assert.Equal(ActionKind.PickupFood, Brain.Decide(Forager with { FoodDistance = Scenario.Life!.PickupRange }).Action);
        Assert.Equal(ActionKind.ApproachFood, Brain.Decide(Forager with { FoodDistance = Scenario.Life.DetectionRange }).Action);
        var searching = Forager with { FoodDistance = null, FoodId = null };
        Assert.Equal(ActionKind.FollowTrail, Brain.Decide(searching).Action);
        var settings = Scenario.Pheromone!;
        Assert.Equal(ActionKind.Explore, Brain.Decide(searching with { Trail = new(0, settings.Threshold, 0) }).Action);
        var blind = new RuleBasedBrain(Scenario.Life, settings with { SensorsEnabled = false });
        Assert.Equal(ActionKind.Explore, blind.Decide(searching).Action);
    }
}
