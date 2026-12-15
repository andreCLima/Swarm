using ArtificialAnts.Core;

namespace ArtificialAnts.AI;

public sealed class TransformerBrain : IBrain, IBatchBrain
{
    private readonly TransformerModel model;
    private readonly LifeConfig life;
    private readonly PheromoneConfig pheromone;
    private readonly TransformerBlock block;

    public TransformerBrain(TransformerModel model, LifeConfig life, PheromoneConfig pheromone)
    {
        model.Validate();
        this.model = model;
        this.life = life;
        this.pheromone = pheromone;
        block = new(model.Width);
    }

    public Goal ChooseGoal(in SensorFrame frame)
    {
        Span<int> tokens = stackalloc int[Tokenizer.Count];
        Tokenizer.Encode(frame, life, pheromone, tokens);
        return block.Forward(tokens, model.Weights.AsSpan(), stackalloc double[Tokenizer.Count],
            stackalloc double[model.Width], stackalloc double[model.Width], stackalloc double[TransformerModel.Goals]);
    }

    public Intent Decide(in SensorFrame frame) =>
        ActionPlanner.Plan(ChooseGoal(frame), frame, life, pheromone);

    public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames)
    {
        var result = new Intent[frames.Length];
        for (int i = 0; i < frames.Length; i++) result[i] = Decide(frames[i]);
        return result;
    }
}

public static class ActionPlanner
{
    public static Intent Plan(Goal goal, in SensorFrame s, LifeConfig life, PheromoneConfig p)
    {
        if (s.Stage == LifeStage.Juvenile || s.Energy <= 0) return new(s.AntId, ActionKind.Rest);
        return goal switch
        {
            Goal.Rest => new(s.AntId, ActionKind.Rest),
            Goal.ReturnNest when !s.AtHome => new(s.AntId, ActionKind.ReturnHome),
            Goal.ReturnNest => new(s.AntId, s.CarryingFood ? ActionKind.DropFood : ActionKind.Rest),
            Goal.SeekFood when !s.CarryingFood && s.FoodId is int id && s.FoodDistance is >= 0
                && s.FoodDistance <= life.DetectionRange =>
                new(s.AntId, s.FoodDistance <= life.PickupRange ? ActionKind.PickupFood : ActionKind.ApproachFood, id),
            Goal.FollowFoodTrail when !s.CarryingFood && p.SensorsEnabled && s.Trail?.Best > p.Threshold =>
                new(s.AntId, ActionKind.FollowTrail),
            _ => new(s.AntId, ActionKind.Explore)
        };
    }
}
