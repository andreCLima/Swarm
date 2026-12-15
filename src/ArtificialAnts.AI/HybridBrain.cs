using ArtificialAnts.Core;

namespace ArtificialAnts.AI;

public sealed class HybridBrain : IBatchBrain, IBrain
{
    private readonly TransformerBrain planner;
    private readonly NeuralBrain executor;
    private readonly HybridConfig settings;

    public HybridBrain(TransformerBrain planner, NeuralBrain executor, HybridConfig settings)
    {
        settings.Validate();
        this.planner = planner;
        this.executor = executor;
        this.settings = settings;
    }

    public Intent Decide(in SensorFrame frame) => DecideBatch([frame])[0];

    public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames)
    {
        var plans = new StrategyPlan[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var s = frames[i];
            if (s.PreviousPlan is { } plan && plan.Tick >= 0 && plan.Tick <= s.Tick &&
                s.Tick - plan.Tick < settings.PlanningIntervalTicks)
            {
                plans[i] = plan;
                continue;
            }
            var objective = planner.ChooseGoal(s) switch
            {
                Goal.ReturnNest => ActionKind.ReturnHome,
                Goal.SeekFood => ActionKind.ApproachFood,
                Goal.FollowFoodTrail => ActionKind.FollowTrail,
                Goal.Rest => ActionKind.Rest,
                Goal.Explore => ActionKind.Explore,
                _ => throw new InvalidOperationException("Objetivo desconhecido.")
            };
            plans[i] = new(s.Tick, objective);
        }
        return executor.DecideBatch(frames, plans, settings.PlanBias);
    }
}

public sealed class MixedBrain(PopulationMix mix, RuleBasedBrain rules, NeuralBrain neural,
    TransformerBrain transformer) : IBatchBrain
{
    public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames)
    {
        var result = new Intent[frames.Length];
        var batch = new List<SensorFrame>();
        var indices = new List<int>();
        for (int i = 0; i < frames.Length; i++)
        {
            var s = frames[i];
            var kind = mix.Controller(s.AntId);
            if (kind == ControllerKind.Neural)
            {
                batch.Add(s);
                indices.Add(i);
                continue;
            }
            var intent = kind == ControllerKind.Rules ? rules.Decide(s) : transformer.Decide(s);
            result[i] = intent with { Controller = kind };
        }
        var decisions = neural.DecideBatch(batch.ToArray());
        for (int j = 0; j < decisions.Length; j++)
            result[indices[j]] = decisions[j] with { Controller = ControllerKind.Neural };
        return result;
    }
}
