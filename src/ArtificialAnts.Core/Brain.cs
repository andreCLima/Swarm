namespace ArtificialAnts.Core;

public enum ActionKind { Rest, Explore, FollowTrail, ApproachFood, PickupFood, ReturnHome, DropFood }

public readonly record struct TrailReadings(double Left, double Center, double Right)
{
    public double Best => Math.Max(Center, Math.Max(Left, Right));
}

public readonly record struct SensorFrame(long Tick, long AntId, LifeStage Stage, double Energy,
    bool CarryingFood, bool AtHome, bool NestHasFood, int? FoodId, double? FoodDistance,
    TrailReadings? Trail)
{
    public StrategyPlan? PreviousPlan { get; init; }
}

public readonly record struct Intent(long AntId, ActionKind Action, int? TargetId = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StrategyPlan? Plan { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ControllerKind? Controller { get; init; }
}

public interface IBrain
{
    Intent Decide(in SensorFrame frame);
}

public sealed class RuleBasedBrain(LifeConfig life, PheromoneConfig? pheromone) : IBrain
{
    public Intent Decide(in SensorFrame frame)
    {
        var id = frame.AntId;
        if (frame.Stage == LifeStage.Juvenile || frame.Energy <= 0)
            return new(id, ActionKind.Rest);
        if (frame.CarryingFood)
            return new(id, frame.AtHome ? ActionKind.DropFood : ActionKind.ReturnHome);
        if (frame.Energy <= life.FeedBelow && frame.NestHasFood)
            return new(id, frame.AtHome ? ActionKind.Rest : ActionKind.ReturnHome);
        if (frame.FoodId is int target && frame.FoodDistance is double distance && distance >= 0 &&
            distance <= life.DetectionRange)
            return new(id, distance <= life.PickupRange ? ActionKind.PickupFood : ActionKind.ApproachFood, target);
        if (pheromone is { SensorsEnabled: true } && frame.Trail is { } trail && trail.Best > pheromone.Threshold)
            return new(id, ActionKind.FollowTrail);
        return new(id, ActionKind.Explore);
    }
}
