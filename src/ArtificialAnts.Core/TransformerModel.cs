using System.Collections.Immutable;
using System.Text.Json;

namespace ArtificialAnts.Core;

public sealed record TransformerModel(int Version, int Width, int Epochs, ulong TrainingSeed,
    ImmutableArray<double> Weights)
{
    public const int Vocabulary = 15, Goals = 5;

    public static int ParameterCount(int width) =>
        (Vocabulary + 1) * width + (width + 1) * (width + Goals);

    public void Validate()
    {
        if (Version != 1 || Width is < 4 or > 64 || Epochs is < 1 or > 500 ||
            Weights.IsDefault || Weights.Length != ParameterCount(Width) ||
            Weights.Any(w => !double.IsFinite(w) || Math.Abs(w) > 1000))
            throw new JsonException("$.Transformer exige modelo v1 com dimensões e pesos válidos.");
    }
}
