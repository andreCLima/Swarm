namespace ArtificialAnts.Core;

public sealed record HistoryEvent(long Tick, long? AntId, string Kind, string? Detail = null);
public sealed record Crossing(long AntId, string Bridge, string Direction, long StartTick,
    long EndTick, long DurationMs, double Energy, bool Carrying);
public sealed record Metric(string Name, double Value, string Unit, string Quality = "OK");
public sealed record TickBatch(long Tick, HistoryEvent[] Events, Crossing[] Crossings, Metric[] Metrics);

public sealed record RecordingOptions(int SnapshotEvery = 200, int MetricsEvery = 10,
    int VisualEvery = 20, int DepositEvery = 100)
{
    public void Validate()
    {
        if (SnapshotEvery < 1 || MetricsEvery < 1 || VisualEvery < 1 || DepositEvery < 1)
            throw new ArgumentException("Os intervalos de gravação devem ser positivos.");
    }
}
