using System.Collections.Immutable;
using System.Text.Json;

namespace ArtificialAnts.Core;

public interface IBatchBrain
{
    Intent[] DecideBatch(ReadOnlySpan<SensorFrame> frames);
}

public sealed record NeuralModel(int Version, int Width, int Epochs, ulong TrainingSeed,
    ImmutableArray<float> Weights)
{
    public const int Inputs = 14, Outputs = 7;

    public static int ParameterCount(int width) =>
        (Inputs + 1) * width + (width + 1) * width + (width + 1) * Outputs;

    public void Validate()
    {
        if (Version != 1 || Width is < 4 or > 128 || Epochs is < 1 or > 500 ||
            Weights.IsDefault || Weights.Length != ParameterCount(Width) ||
            Weights.Any(w => !float.IsFinite(w) || Math.Abs(w) > 1000))
            throw new JsonException("$.Neural exige modelo v1 com dimensões e pesos válidos.");
    }
}

public sealed record RewardConfig(double Pickup = 10, double Delivery = 20,
    double Death = -10, double EnergyCost = 0.1)
{
    public void Validate()
    {
        if (Pickup is < 0 or > 1000 || Delivery is < 0 or > 1000 ||
            Death is < -1000 or > 0 || EnergyCost is < 0 or > 1000 ||
            !double.IsFinite(Pickup + Delivery + Death + EnergyCost))
            throw new JsonException("$.Reward contém coeficientes inválidos.");
    }
}

public readonly record struct AgentReward(long AntId, double Value, bool Done);
