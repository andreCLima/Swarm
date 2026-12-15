using ArtificialAnts.Runtime;
using ArtificialAnts.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class LabTests
{
    private static readonly BatchRequest Plan = new("Piloto", ["exp-002", "hybrid"],
        ["classic", "double-bridge"], ["0", "18446744073709551615"], 11);

    [Fact]
    public void RejectsInvalidOrRepeatedConditionsBeforeRunning()
    {
        var batch = new ExperimentBatch();
        foreach (var invalid in new[] { Plan with { Seeds = ["1", "01"] }, Plan with { Seeds = ["-1"] },
            Plan with { Seeds = ["18446744073709551616"] }, Plan with { Maps = [] },
            Plan with { Ticks = 0 }, Plan with { Scenarios = ["../unknown"] },
            Plan with { Maps = ["classic", "classic"] }, Plan with { Name = " " },
            Plan with { Seeds = Enumerable.Range(0, 26).Select(i => i.ToString()).ToArray() } })
            Assert.Throws<ArgumentException>(() => batch.Create(invalid));
    }

    [Fact]
    public void CrossesSeedsMapsAndScenariosAndPreservesReportAfterReopening()
    {
        using var store = new HistoryStore(":memory:");
        var batch = new ExperimentBatch();
        var report = batch.Create(Plan);
        batch.Execute(store, report, value => report = value, CancellationToken.None);
        Assert.Equal(8, report.Results.Length);
        Assert.Equal(4, report.Summary.Length);
        Assert.Equal(8, report.Results.DistinctBy(r => (r.Seed, r.Map, r.Scenario)).Count());
        Assert.Equal(8, store.Catalog().Count);
        foreach (var result in report.Results)
        {
            var frame = store.Visual(result.RunId, Plan.Ticks)!;
            Assert.Equal(Plan.Ticks, frame.Tick);
            Assert.Equal(result.Delivered, frame.Totals.Delivered);
            Assert.InRange(result.Area, 0, 100);
            Assert.Equal(result.Energy, store.Samples(result.RunId, 10, 11).Single(m => m.Name == "EnergyConsumption").Value);
        }
        var csv = BatchExports.Csv(report);
        Assert.Equal(9, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Contains(Plan.Seeds[1], csv);
        Assert.Contains("Bifurcação", BatchExports.Markdown(report));
        store.SaveBatch(report.Id, System.Text.Json.JsonSerializer.Serialize(report with { Status = "finished" }));
        var reopened = new ExperimentLab(store, NullLogger<ExperimentLab>.Instance);
        Assert.Equal(report.Results, reopened.Find(report.Id)!.Results);
    }

    [Fact]
    public void RepetitionMatchesHashesAndCancellationKeepsCompletedRuns()
    {
        using var store = new HistoryStore(":memory:");
        var batch = new ExperimentBatch();
        var report = batch.Create(Plan);
        using var source = new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(() => batch.Execute(store, report, value =>
        {
            report = value;
            if (value.Results.Length == 1 && value.CurrentRun != null) source.Cancel();
        }, source.Token));
        var first = Assert.Single(report.Results);
        Assert.NotNull(store.Visual(report.CurrentRun!, 0));
        var copy = batch.Create(Plan with { Scenarios = ["exp-002"], Maps = ["classic"], Seeds = ["0"] });
        batch.Execute(store, copy, value => copy = value, CancellationToken.None);
        Assert.Equal(first.StateHash, Assert.Single(copy.Results).StateHash);
        Assert.NotEqual(first.RunId, copy.Results[0].RunId);
    }
}
