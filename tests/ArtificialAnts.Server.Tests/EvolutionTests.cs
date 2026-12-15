using System.Text.Json;
using ArtificialAnts.Core;
using ArtificialAnts.Runtime;
using ArtificialAnts.Simulation;
using ArtificialAnts.Storage;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class EvolutionTests
{
    private static ExperimentConfig Scenario(bool selection = true)
    {
        var name = selection ? "exp-005.json" : "exp-005-control.json";
        return ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name)));
    }

    private static ExperimentConfig Small(int population, double rate)
    {
        var c = Scenario();
        return c with
        {
            Simulation = c.Simulation with { InitialPopulation = population },
            Colony = new(100, population + 4),
            Life = c.Life! with { BirthIntervalMs = 100 },
            Evolution = c.Evolution! with
            {
                Genes = [.. c.Evolution!.Genes.Select(g => g with { MutationRate = rate })]
            }
        };
    }

    [Fact]
    public void ControlChangesOnlyTournamentAndStartsWithIdenticalFounders()
    {
        var selection = Scenario();
        var control = Scenario(false);
        Assert.Equal(1, control.Evolution!.TournamentSize);
        Assert.Equal(selection.Hash, (control with { Evolution = control.Evolution with { TournamentSize = 5 } }).Hash);
        var a = EngineFactory.Create(selection);
        var b = EngineFactory.Create(control);
        Assert.Equal(500, a.Frame.Ants.Length);
        for (int i = 0; i < 29; i++) { a.Step(); b.Step(); }
        Assert.Equal(JsonSerializer.Serialize(a.Frame), JsonSerializer.Serialize(b.Frame));
        Assert.True(a.Frame.Ants.Select(t => t.Genetics![Trait.Speed]).Distinct().Count() > 1);
    }

    [Fact]
    public void TournamentChoosesTwoTopDeliverersAndInheritsOnlyTheirValuesWithoutMutation()
    {
        var c = Small(5, 0);
        var state = EngineFactory.Create(c).Capture();
        var parents = state.Frame.Ants.Select(a => a with
        {
            Genetics = a.Genetics! with { Deliveries = (int)a.Id }
        }).ToArray();
        var engine = SimulationEngine.Restore(state with { Frame = state.Frame with { Ants = [.. parents] } },
            EngineFactory.Brain(c));
        engine.Step();
        var child = engine.Frame.Ants.Last().Genetics!;
        Assert.Equal(5L, child.ParentA);
        Assert.Equal(4L, child.ParentB);
        Assert.Equal(1, child.Generation);
        Assert.Equal(0, child.Mutations);
        foreach (var trait in Enum.GetValues<Trait>())
            Assert.True(child[trait] == parents[4].Genetics![trait] || child[trait] == parents[3].Genetics![trait]);
    }

    [Fact]
    public void MutationIsBoundedAndStockIsChargedOnlyForAdmittedOffspring()
    {
        var c = Small(2, 1);
        var engine = EngineFactory.Create(c);
        for (int i = 0; i < 8; i++) engine.Step();
        var frame = engine.Frame;
        Assert.Equal(4, frame.Totals.Births);
        Assert.Equal(40, frame.Evolution!.MutationCount);
        Assert.Equal(100 - 4 * c.Life!.BirthCost, frame.World.Nest.FoodStore);
        foreach (var child in frame.Ants.Skip(2))
        {
            var profile = child.Genetics!;
            Assert.NotEqual(profile.ParentA, profile.ParentB);
            foreach (var trait in Enum.GetValues<Trait>())
            {
                var gene = c.Evolution!.Genes[(int)trait];
                Assert.InRange(profile[trait], gene.Min, gene.Max);
                Assert.Contains(frame.Ants.Take(2), a =>
                    Math.Abs(a.Genetics![trait] - profile[trait]) <= (gene.Max - gene.Min) * c.Evolution.MutationStep);
            }
        }
        var solitary = EngineFactory.Create(Small(1, 1));
        solitary.Step();
        Assert.Single(solitary.Frame.Ants);
        Assert.Equal(100, solitary.Frame.World.Nest.FoodStore);
    }

    [Fact]
    public void RestoredBranchReplaysParentsMutationsAndGenerationMetrics()
    {
        using var db = new HistoryStore(":memory:");
        var run = new RecordedRun(db, EngineFactory.Create(Small(5, .5)), new RecordingOptions(SnapshotEvery: 2));
        run.Step();
        run.Step();
        var replay = RecordedRun.Resume(db, run.Id);
        for (int i = 0; i < 18; i++) { run.Step(); replay.Step(); }
        Assert.Equal(run.Capture(), replay.Capture());
        Assert.Equal("Selection-v1", db.Catalog()[0].Brain);
        var metrics = db.Samples(run.Id, 19, 20);
        Assert.Contains(metrics, m => m.Name == "GeneticDiversity" && m.Value > 0);
        Assert.Contains(metrics, m => m.Name == "Generation" && m.Value == 1);
        Assert.Equal(10, metrics.Count(m => m.Name.StartsWith("TraitMean.")));
        Assert.Equal(10, metrics.Count(m => m.Name.StartsWith("TraitVariance.")));
        Assert.NotNull(db.Visual(run.Id, 20)!.Ants.Last().Genetics);
    }

    [Fact]
    public void InvalidGenesAndMissingProfilesAreRejected()
    {
        var c = Scenario();
        var settings = c.Evolution!;
        var bad = settings.Genes[0] with { MutationRate = 1.1 };
        Assert.Throws<JsonException>(() => ExperimentConfig.Parse((c with
            { Evolution = settings with { Genes = settings.Genes.SetItem(0, bad) } }).CanonicalJson));
        Assert.Throws<JsonException>(() => (settings with { TournamentSize = 0 }).Validate());
        Assert.Throws<JsonException>(() => (settings with { MutationStep = -1 }).Validate());
        var state = EngineFactory.Create(c).Capture();
        var modified = state.Frame.Ants.SetItem(0, state.Frame.Ants[0] with { Genetics = null });
        Assert.Throws<InvalidDataException>(() => SimulationEngine.Restore(
            state with { Frame = state.Frame with { Ants = modified } }, EngineFactory.Brain(c)));
    }
}
