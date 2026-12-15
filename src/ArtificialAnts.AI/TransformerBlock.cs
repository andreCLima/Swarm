using ArtificialAnts.Core;

namespace ArtificialAnts.AI;

public enum Goal { Rest, ReturnNest, SeekFood, FollowFoodTrail, Explore }

public static class Tokenizer
{
    public const int Count = 7;

    public static void Encode(in SensorFrame s, LifeConfig life, PheromoneConfig p, Span<int> tokens)
    {
        if (!double.IsFinite(s.Energy) || s.Energy < 0 || s.Energy > life.MaxEnergy)
            throw new ArgumentException("Energia inválida.");
        tokens[0] = s.Stage == LifeStage.Juvenile ? 0 : 1;
        tokens[1] = s.Energy <= 0 ? 2 : s.Energy <= life.FeedBelow ? 3 : 4;
        tokens[2] = s.CarryingFood ? 5 : 6;
        tokens[3] = s.AtHome ? 7 : 8;
        tokens[4] = s.NestHasFood ? 9 : 10;
        tokens[5] = s.FoodId.HasValue && s.FoodDistance is >= 0 &&
            s.FoodDistance <= life.DetectionRange ? 11 : 12;
        tokens[6] = p.SensorsEnabled && s.Trail?.Best > p.Threshold ? 13 : 14;
    }
}

public static class Embedding
{
    public static ReadOnlySpan<double> Lookup(ReadOnlySpan<double> weights, int token, int width)
    {
        if ((uint)token >= TransformerModel.Vocabulary) throw new ArgumentOutOfRangeException(nameof(token));
        return weights.Slice(token * width, width);
    }
}

public static class Attention
{
    public static void Softmax(Span<double> scores)
    {
        double max = scores[0], sum = 0;
        foreach (double score in scores) max = Math.Max(max, score);
        for (int i = 0; i < scores.Length; i++) sum += scores[i] = Math.Exp(scores[i] - max);
        for (int i = 0; i < scores.Length; i++) scores[i] /= sum;
    }

    // One learned query attends to the sensor set. Keys and values share embeddings.
    public static void Pool(ReadOnlySpan<int> tokens, ReadOnlySpan<double> weights,
        ReadOnlySpan<double> query, Span<double> probabilities, Span<double> context)
    {
        int d = query.Length;
        for (int i = 0; i < tokens.Length; i++)
        {
            var key = Embedding.Lookup(weights, tokens[i], d);
            double dot = 0;
            for (int j = 0; j < d; j++) dot += query[j] * key[j];
            probabilities[i] = dot / Math.Sqrt(d);
        }
        Softmax(probabilities);
        query.CopyTo(context);
        for (int i = 0; i < tokens.Length; i++)
        {
            var value = Embedding.Lookup(weights, tokens[i], d);
            for (int j = 0; j < d; j++) context[j] += probabilities[i] * value[j];
        }
    }
}

public static class FeedForward
{
    public static void Dense(ReadOnlySpan<double> input, ReadOnlySpan<double> weights, Span<double> output)
    {
        for (int i = 0; i < output.Length; i++)
        {
            int offset = i * (input.Length + 1);
            double sum = weights[offset];
            for (int j = 0; j < input.Length; j++) sum += input[j] * weights[offset + j + 1];
            output[i] = sum;
        }
    }

    public static void Residual(ReadOnlySpan<double> input, ReadOnlySpan<double> weights, Span<double> hidden)
    {
        Dense(input, weights, hidden);
        for (int i = 0; i < hidden.Length; i++) hidden[i] = input[i] + Math.Tanh(hidden[i]);
    }
}

public static class OutputHead
{
    public static Goal Predict(ReadOnlySpan<double> hidden, ReadOnlySpan<double> weights, Span<double> scores)
    {
        FeedForward.Dense(hidden, weights, scores);
        int best = 0;
        for (int i = 1; i < scores.Length; i++)
            if (scores[i] > scores[best]) best = i;
        return (Goal)best;
    }
}

public readonly struct TransformerBlock(int width)
{
    public int QueryOffset => TransformerModel.Vocabulary * width;
    public int FeedOffset => QueryOffset + width;
    public int HeadOffset => FeedOffset + width * (width + 1);

    public Goal Forward(ReadOnlySpan<int> tokens, ReadOnlySpan<double> weights,
        Span<double> attention, Span<double> context, Span<double> hidden, Span<double> scores)
    {
        Attention.Pool(tokens, weights, weights[QueryOffset..FeedOffset], attention, context);
        FeedForward.Residual(context, weights[FeedOffset..HeadOffset], hidden);
        return OutputHead.Predict(hidden, weights[HeadOffset..], scores);
    }
}
