using ArtificialAnts.AI;
using ArtificialAnts.Core;

namespace ArtificialAnts.Training;

public sealed record TrainingResult(NeuralModel Model, double InitialLoss, double FinalLoss, double Accuracy);

public static class OfflineTrainer
{
    public static TrainingResult Train(ExperimentConfig config, IRandomSource random, int width, int epochs)
    {
        if (config.Life is not { } life || config.Pheromone is not { SensorsEnabled: true } p)
            throw new ArgumentException("O treino exige Life e sensores de trilha ativos.");
        if (width is < 4 or > 128 || epochs is < 1 or > 500)
            throw new ArgumentException("Largura 4–128 e épocas 1–500.");
        var teacher = new RuleBasedBrain(life, p);
        var weights = new float[NeuralModel.ParameterCount(width)];
        for (int i = 0; i < weights.Length; i++)
        {
            var unit = (random.Draw(RandomStream.BrainRandom, 0, i, 1, 0) >> 11) / 9007199254740992d;
            weights[i] = (float)((2 * unit - 1) * Math.Sqrt(6d / width));
        }

        var train = Examples(life, p, false).ToArray();
        // Zero-energy cases are identical in both grids. Keep them only in training.
        var validation = Examples(life, p, true).Where(s => s.Energy > 0).ToArray();
        var initial = Evaluate(validation);
        for (int epoch = 1; epoch <= epochs; epoch++)
        {
            for (int i = train.Length - 1; i > 0; i--)
            {
                int j = (int)(random.Draw(RandomStream.BrainRandom, epoch, i, 2, 0) % (uint)(i + 1));
                (train[i], train[j]) = (train[j], train[i]);
            }
            foreach (var batch in train.Chunk(32)) Evaluate(batch, true);
        }
        var final = Evaluate(validation);
        return new(new(1, width, epochs, config.Simulation.Seed, [.. weights]),
            initial.Loss, final.Loss, final.Accuracy);

        (double Loss, double Accuracy) Evaluate(SensorFrame[] batch, bool update = false)
        {
            var input = new Tensor(batch.Length, NeuralModel.Inputs);
            for (int i = 0; i < batch.Length; i++)
                NeuralBrain.Encode(batch[i], life, p, input.Row(i));
            var (first, second, scores) = Network.Forward(input, weights, width);
            double loss = 0;
            int hits = 0;
            for (int i = 0; i < batch.Length; i++)
            {
                var row = scores.Row(i);
                int target = (int)teacher.Decide(batch[i]).Action;
                int best = 0;
                for (int j = 1; j < row.Length; j++)
                    if (row[j] > row[best]) best = j;
                if (best == target) hits++;
                float max = row[best], sum = 0;
                loss += max - row[target];
                for (int j = 0; j < row.Length; j++) sum += row[j] = MathF.Exp(row[j] - max);
                loss += Math.Log(sum);
                for (int j = 0; j < row.Length; j++) row[j] = row[j] / sum - (j == target ? 1 : 0);
            }
            if (update)
            {
                int a = (NeuralModel.Inputs + 1) * width;
                int b = a + (width + 1) * width;
                var d2 = Backward(second, scores, weights.AsSpan(b));
                var d1 = Backward(first, d2, weights.AsSpan(a, b - a));
                Backward(input, d1, weights.AsSpan(0, a));
            }
            return (loss / batch.Length, (double)hits / batch.Length);
        }
    }

    private static Tensor Backward(Tensor input, Tensor outputGradient, Span<float> weights)
    {
        var gradient = new float[weights.Length];
        var previous = new Tensor(input.Rows, input.Columns);
        for (int i = 0; i < input.Rows; i++)
        {
            var x = input.Row(i);
            var dx = previous.Row(i);
            var dy = outputGradient.Row(i);
            for (int j = 0; j < dy.Length; j++)
            {
                int offset = j * (input.Columns + 1);
                gradient[offset] += dy[j];
                for (int k = 0; k < x.Length; k++)
                {
                    int index = offset + k + 1;
                    gradient[index] += dy[j] * x[k];
                    if (x[k] > 0) dx[k] += dy[j] * weights[index];
                }
            }
        }
        for (int i = 0; i < weights.Length; i++) weights[i] -= 0.08f * gradient[i] / input.Rows;
        return previous;
    }

    internal static IEnumerable<SensorFrame> Examples(LifeConfig life, PheromoneConfig p, bool heldOut)
    {
        double r = heldOut ? .63 : .35;
        double strong = p.Threshold + r;
        double?[] distances = [null, r * life.PickupRange, life.PickupRange +
            r * (life.DetectionRange - life.PickupRange)];
        TrailReadings?[] trails = [null, new(0, p.Threshold * r, 0), new(strong, 0, 0),
            new(0, strong, 0), new(0, 0, strong)];
        double[] energies = [0, r * life.FeedBelow, life.FeedBelow + r * (life.MaxEnergy - life.FeedBelow),
            life.MaxEnergy * (heldOut ? .98 : 1)];
        long id = 0;
        foreach (var stage in Enum.GetValues<LifeStage>())
        foreach (var energy in energies)
        foreach (bool home in new[] { false, true })
        foreach (bool stock in new[] { false, true })
        foreach (bool carrying in new[] { false, true })
        foreach (var distance in distances)
        foreach (var trail in trails)
        {
            if ((carrying || stage == LifeStage.Juvenile || energy == 0) && (distance != null || trail != null)) continue;
            if (distance != null && trail != null) continue;
            yield return new(0, ++id, stage, energy, carrying, home, stock,
                distance == null ? null : 1, distance, trail);
        }
    }
}
