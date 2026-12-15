using ArtificialAnts.AI;
using ArtificialAnts.Core;

namespace ArtificialAnts.Training;

public sealed record TransformerResult(TransformerModel Model, double InitialLoss, double FinalLoss,
    double Accuracy, int TrainingCount, int ValidationCount);

public static class TransformerTrainer
{
    private sealed record Example(int[] Tokens, Goal Goal);

    public static TransformerResult Train(ExperimentConfig config, IRandomSource random, int width, int epochs)
    {
        if (config.Life is not { } life || config.Pheromone is not { SensorsEnabled: true } p)
            throw new ArgumentException("O treino exige Life e sensores de trilha ativos.");
        if (width is < 4 or > 64 || epochs is < 1 or > 500)
            throw new ArgumentException("Largura 4–64 e épocas 1–500.");

        var teacher = new RuleBasedBrain(life, p);
        var grid = new Dictionary<string, Example>();
        foreach (var s in OfflineTrainer.Examples(life, p, false))
        {
            int[] tokens = new int[Tokenizer.Count];
            Tokenizer.Encode(s, life, p, tokens);
            var goal = teacher.Decide(s).Action switch
            {
                ActionKind.Rest when s.Stage != LifeStage.Juvenile && s.Energy > 0 && s.AtHome
                    && s.NestHasFood && s.Energy <= life.FeedBelow => Goal.ReturnNest,
                ActionKind.Rest => Goal.Rest,
                ActionKind.DropFood or ActionKind.ReturnHome => Goal.ReturnNest,
                ActionKind.ApproachFood or ActionKind.PickupFood => Goal.SeekFood,
                ActionKind.FollowTrail => Goal.FollowFoodTrail,
                ActionKind.Explore => Goal.Explore,
                _ => throw new InvalidOperationException()
            };
            grid.TryAdd(string.Join(',', tokens), new(tokens, goal));
        }

        // Reserve every fifth unique state within each goal before shuffling.
        var groups = grid.Values.GroupBy(e => e.Goal).ToArray();
        var train = groups.SelectMany(g => g.Where((_, i) => i % 5 != 0)).ToArray();
        var validation = groups.SelectMany(g => g.Where((_, i) => i % 5 == 0)).ToArray();
        var block = new TransformerBlock(width);
        var weights = new double[TransformerModel.ParameterCount(width)];
        for (int i = 0; i < weights.Length; i++)
        {
            double unit = (random.Draw(RandomStream.BrainRandom, 0, i, 1, 0) >> 11) / 9007199254740992d;
            weights[i] = (2 * unit - 1) * Math.Sqrt(3d / width);
        }
        var initial = Evaluate(validation, 0);
        for (int epoch = 1; epoch <= epochs; epoch++)
        {
            for (int i = train.Length - 1; i > 0; i--)
            {
                int j = (int)(random.Draw(RandomStream.BrainRandom, epoch, i, 2, 0) % (uint)(i + 1));
                (train[i], train[j]) = (train[j], train[i]);
            }
            Evaluate(train, 0.05 / (1 + epoch * 0.005));
        }
        var final = Evaluate(validation, 0);
        return new(new(1, width, epochs, config.Simulation.Seed, [.. weights]),
            initial.Loss, final.Loss, final.Accuracy, train.Length, validation.Length);

        (double Loss, double Accuracy) Evaluate(Example[] examples, double rate)
        {
            Span<double> attention = stackalloc double[Tokenizer.Count];
            Span<double> context = stackalloc double[width];
            Span<double> hidden = stackalloc double[width];
            Span<double> scores = stackalloc double[TransformerModel.Goals];
            double loss = 0;
            int hits = 0;
            foreach (var e in examples)
            {
                var predicted = block.Forward(e.Tokens, weights, attention, context, hidden, scores);
                if (predicted == e.Goal) hits++;
                Attention.Softmax(scores);
                loss -= Math.Log(scores[(int)e.Goal]);
                if (rate == 0) continue;
                scores[(int)e.Goal]--;
                Update(block, weights, e.Tokens, attention, context, hidden, scores, rate);
            }
            return (loss / examples.Length, (double)hits / examples.Length);
        }
    }

    private static void Update(TransformerBlock block, Span<double> weights, int[] tokens,
        Span<double> attention, Span<double> context, Span<double> hidden, Span<double> error, double rate)
    {
        int d = context.Length;
        Span<double> dh = stackalloc double[d];
        dh.Clear();
        DenseStep(weights[block.HeadOffset..], hidden, error, dh, rate);
        Span<double> dc = stackalloc double[d];
        dh.CopyTo(dc);
        for (int j = 0; j < d; j++)
        {
            double activation = hidden[j] - context[j];
            dh[j] *= 1 - activation * activation;
        }
        DenseStep(weights[block.FeedOffset..block.HeadOffset], context, dh, dc, rate);

        // Differentiate both paths through the shared key/value embeddings.
        var query = weights[block.QueryOffset..block.FeedOffset];
        Span<double> dq = stackalloc double[d];
        dc.CopyTo(dq);
        for (int i = 0; i < tokens.Length; i++)
        {
            var vector = weights.Slice(tokens[i] * d, d);
            double dot = 0;
            for (int j = 0; j < d; j++) dot += dc[j] * (vector[j] - context[j] + query[j]);
            double scale = attention[i] * dot / Math.Sqrt(d);
            for (int j = 0; j < d; j++)
            {
                dq[j] += scale * vector[j];
                vector[j] -= rate * (attention[i] * dc[j] + scale * query[j]);
            }
        }
        for (int j = 0; j < d; j++) query[j] -= rate * dq[j];
    }

    private static void DenseStep(Span<double> weights, Span<double> input, Span<double> error,
        Span<double> previous, double rate)
    {
        int index = 0;
        foreach (double delta in error)
        {
            weights[index++] -= rate * delta;
            for (int j = 0; j < input.Length; j++)
            {
                previous[j] += delta * weights[index];
                weights[index++] -= rate * delta * input[j];
            }
        }
    }
}
