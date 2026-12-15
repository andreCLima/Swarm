using ArtificialAnts.Core;

namespace ArtificialAnts.AI;

public sealed class NeuralBrain : IBatchBrain, IBrain
{
    private readonly NeuralModel model;
    private readonly LifeConfig life;
    private readonly PheromoneConfig pheromone;

    public NeuralBrain(NeuralModel model, LifeConfig life, PheromoneConfig pheromone)
    {
        model.Validate();
        this.model = model;
        this.life = life;
        this.pheromone = pheromone;
    }

    public static void Encode(in SensorFrame s, LifeConfig life, PheromoneConfig p, Span<float> row)
    {
        static float Signal(double value) => (float)(value / (1 + value));
        var trail = p.SensorsEnabled ? s.Trail : null;
        row[0] = s.Stage == LifeStage.Juvenile ? 1 : 0;
        row[1] = s.Energy <= 0 ? 1 : 0;
        row[2] = (float)(s.Energy / life.MaxEnergy);
        row[3] = s.Energy <= life.FeedBelow ? 1 : 0;
        row[4] = s.CarryingFood ? 1 : 0;
        row[5] = s.AtHome ? 1 : 0;
        row[6] = s.NestHasFood ? 1 : 0;
        row[7] = s.FoodId.HasValue ? 1 : 0;
        row[8] = (float)((s.FoodDistance ?? 0) / life.DetectionRange);
        row[9] = s.FoodDistance <= life.PickupRange ? 1 : 0;
        row[10] = Signal(trail?.Left ?? 0);
        row[11] = Signal(trail?.Center ?? 0);
        row[12] = Signal(trail?.Right ?? 0);
        row[13] = trail?.Best > p.Threshold ? 1 : 0;
        foreach (var value in row)
            if (!float.IsFinite(value) || value is < 0 or > 1)
                throw new ArgumentException("Sensor fora da faixa normalizada.");
    }

    public Intent Decide(in SensorFrame frame) => DecideBatch([frame])[0];

    public Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames) => DecideBatch(frames, [], 0);

    internal Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames, ReadOnlySpan<StrategyPlan> plans, float bias)
    {
        var x = new Tensor(frames.Length, NeuralModel.Inputs);
        for (int i = 0; i < frames.Length; i++) Encode(frames[i], life, pheromone, x.Row(i));
        var logits = Network.Forward(x, model.Weights.AsSpan(), model.Width).Scores;
        var result = new Intent[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var s = frames[i];
            var scores = logits.Row(i);
            if (!plans.IsEmpty)
            {
                var preferred = plans[i].Objective switch
                {
                    ActionKind.ReturnHome when s.AtHome => s.CarryingFood ? ActionKind.DropFood : ActionKind.Rest,
                    ActionKind.ApproachFood when s.FoodDistance <= life.PickupRange => ActionKind.PickupFood,
                    var action => action
                };
                scores[(int)preferred] += bias;
            }
            var best = ActionKind.Rest;
            for (int j = 1; j < scores.Length; j++)
            {
                var action = (ActionKind)j;
                if (scores[j] > scores[(int)best] && Allowed(action, s)) best = action;
            }
            result[i] = new(s.AntId, best,
                best is ActionKind.PickupFood or ActionKind.ApproachFood ? s.FoodId : null)
            {
                Plan = plans.IsEmpty ? null : plans[i]
            };
        }
        return result;
    }

    private bool Allowed(ActionKind action, SensorFrame s) =>
        s.Stage != LifeStage.Juvenile && s.Energy > 0 && (action switch
        {
            ActionKind.DropFood => s.AtHome && s.CarryingFood,
            ActionKind.ReturnHome => !s.AtHome,
            ActionKind.ApproachFood => !s.CarryingFood && s.FoodId.HasValue,
            ActionKind.PickupFood => !s.CarryingFood && s.FoodId.HasValue && s.FoodDistance <= life.PickupRange,
            ActionKind.FollowTrail => pheromone.SensorsEnabled && s.Trail?.Best > pheromone.Threshold,
            ActionKind.Explore => true,
            _ => false
        });
}
