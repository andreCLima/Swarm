using ArtificialAnts.Runtime;

namespace ArtificialAnts.Server;

public sealed class PerformanceMonitor(ColonyRunner runner) : BackgroundService
{
    private volatile PerformanceSample? latest;
    public PerformanceSample? Latest => latest;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var meter = new PerformanceMeter();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            latest = meter.Sample(runner.TakeCounts());
    }
}
