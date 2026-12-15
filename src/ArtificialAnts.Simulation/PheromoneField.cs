using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed class PheromoneField
{
    private readonly PheromoneConfig settings;
    private readonly int columns, rows;
    private readonly double diffusion, retention;
    private readonly bool[] open;
    private readonly List<(int A, int B)> edges = new();
    private readonly double[] pending;
    private double[] current, next;
    private long deposits;

    public PheromoneField(World world, PheromoneConfig settings, int durationMs)
    {
        settings.Validate();
        this.settings = settings;
        columns = (int)world.Width / settings.CellSize;
        rows = (int)world.Height / settings.CellSize;
        var cells = columns * rows;
        current = new double[cells * 3];
        next = new double[current.Length];
        pending = new double[current.Length];
        open = new bool[cells];
        diffusion = (1 - Math.Pow(1 - settings.DiffusionRate, durationMs / 1000d)) / 4;
        retention = Math.Pow(1 - settings.EvaporationRate, durationMs / 1000d);

        Position Center(int i) => new((i % columns + .5) * settings.CellSize,
            (i / columns + .5) * settings.CellSize);
        void Connect(int i, int j)
        {
            if (open[j] && SimulationEngine.CanMove(world, Center(i), Center(j)))
                edges.Add((i*3, j*3));
        }
        for (int i = 0; i < cells; i++)
        {
            open[i] = SimulationEngine.CanMove(world, Center(i), Center(i));
            if (!open[i]) continue;
            if (i % columns > 0) Connect(i, i-1);
            if (i >= columns) Connect(i, i-columns);
        }
    }

    private int Index(Position p)
    {
        if (!(p.X >= 0 && p.X < columns * settings.CellSize &&
              p.Y >= 0 && p.Y < rows * settings.CellSize)) return -1;
        int i = (int)(p.Y / settings.CellSize) * columns + (int)(p.X / settings.CellSize);
        return open[i] ? 3 * i : -1;
    }

    public bool Deposit(TrailKind kind, Position position, double amount)
    {
        var i = Index(position);
        if (i < 0 || !double.IsFinite(amount) || amount <= 0) return false;
        pending[i + (int)kind] += amount;
        deposits++;
        return true;
    }

    public double Detect(TrailKind kind, Position position)
    {
        var i = Index(position);
        return i < 0 ? 0 : current[i + (int)kind];
    }

    public void Advance()
    {
        for (int i = 0; i < current.Length; i++)
        {
            current[i] += pending[i];
            next[i] = current[i];
        }
        Array.Clear(pending);
        // Every open edge exchanges equal and opposite amounts from the same source grid.
        foreach (var (a,b) in edges)
        {
            for (int k=0; k<3; k++)
            {
                var flow = diffusion * (current[a+k] - current[b+k]);
                next[a+k] -= flow;
                next[b+k] += flow;
            }
        }
        for (int i = 0; i < next.Length; i++)
            next[i] = Math.Max(0, next[i] * retention);
        (current, next) = (next, current);
    }

    public PheromoneFrame Capture(int following)
    {
        Span<double> totals = stackalloc double[3];
        totals.Clear();
        var heat = new byte[current.Length];
        for (int i = 0; i < current.Length; i++)
        {
            totals[i%3] += current[i];
            // Fixed visual scale. Sensors always sample the full-precision field.
            heat[i] = (byte)Math.Round(255 * current[i] / (current[i] + .5));
        }
        return new(columns, rows, Convert.ToBase64String(heat), settings.SensorsEnabled,
            deposits, following, totals[0], totals[1], totals[2]);
    }

    internal double[] CopyConcentrations() => (double[])current.Clone();

    internal void Restore(double[] concentrations, long count)
    {
        if (concentrations.Length != current.Length || count < 0 ||
            concentrations.Any(v => !double.IsFinite(v) || v < 0))
            throw new InvalidDataException("Campo de feromônios inválido.");
        concentrations.CopyTo(current, 0);
        deposits = count;
        Array.Clear(pending);
    }
}
