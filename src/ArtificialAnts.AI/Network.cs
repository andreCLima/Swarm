using ArtificialAnts.Core;

namespace ArtificialAnts.AI;

public sealed class Tensor
{
    public int Rows { get; }
    public int Columns { get; }
    private readonly float[] values;

    public Tensor(int rows, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        Rows = rows;
        Columns = columns;
        values = new float[checked(rows * columns)];
    }

    public Span<float> Row(int index) => values.AsSpan(checked(index * Columns), Columns);
}

public static class Network
{
    // Each output neuron stores its bias followed by its incoming weights.
    public static Tensor Dense(Tensor input, ReadOnlySpan<float> weights, int size, bool relu)
    {
        int stride = input.Columns + 1;
        if (weights.Length != checked(stride * size)) throw new ArgumentException("Dimensões incompatíveis.");
        var result = new Tensor(input.Rows, size);
        for (int i = 0; i < input.Rows; i++)
        {
            var x = input.Row(i);
            var y = result.Row(i);
            for (int j = 0; j < size; j++)
            {
                var w = weights.Slice(j * stride, stride);
                float sum = w[0];
                for (int k = 0; k < x.Length; k++) sum += x[k] * w[k + 1];
                y[j] = relu ? Math.Max(0, sum) : sum;
            }
        }
        return result;
    }

    public static (Tensor First, Tensor Second, Tensor Scores) Forward(Tensor x, ReadOnlySpan<float> weights, int width)
    {
        int a = (NeuralModel.Inputs + 1) * width;
        int b = a + (width + 1) * width;
        var first = Dense(x, weights[..a], width, true);
        var second = Dense(first, weights[a..b], width, true);
        return (first, second, Dense(second, weights[b..], NeuralModel.Outputs, false));
    }
}
