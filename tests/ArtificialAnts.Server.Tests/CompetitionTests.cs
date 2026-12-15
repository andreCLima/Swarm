using ArtificialAnts.Runtime;
using Xunit;

namespace ArtificialAnts.Server.Tests;

public class CompetitionTests
{
    private static readonly MatchPlan Plan = new("exp-002", "hybrid", "food", 42, 600, true, false);

    [Fact]
    public void MirroredRoundsReproduceFoodBalanceAndExchangeStrategies()
    {
        var first = new Competition(Plan with { Passages = true });
        var replay = new Competition(Plan with { Passages = true });
        var left = first.Red.World.Nest.Position;
        while (!first.Finished)
        {
            first.Step();
            replay.Step();
            Assert.Equal(first.Red.Tick, first.Blue.Tick);
            Assert.Equal(first.Red.World.Food, first.Blue.World.Food);
            Assert.Equal(360, first.Red.World.Food.Sum(s => s.Quantity) +
                first.Red.Totals.Collected + first.Blue.Totals.Collected);
        }
        Assert.Equal(first.Results.ToArray(), replay.Results.ToArray());
        Assert.Equal(first.Results[0].Red.Strategy, first.Results[1].Blue.Strategy);
        Assert.Equal(left, first.Red.World.Nest.Position);
        Assert.All(first.Table(), row => Assert.Equal(1, row.Played));
        Assert.True(first.Results.Sum(r => r.Red.Points + r.Blue.Points) > 0);
    }

    [Fact]
    public void LeagueGivesEveryStrategyTwoGamesAgainstEveryOpponent()
    {
        var league = new Competition(Plan with { Mode = "league", Ticks = 1 });
        for (int i = 0; i < 13; i++) league.Step();
        Assert.True(league.Finished);
        Assert.Equal(12, league.Results.Select(r => (r.Red.Strategy, r.Blue.Strategy)).Distinct().Count());
        Assert.Equal(4, league.Table().Length);
        Assert.All(league.Table(), s => Assert.Equal(3, s.Draws));
    }

    [Theory]
    [InlineData("survival")]
    [InlineData("territory")]
    [InlineData("scarcity")]
    [InlineData("evolution")]
    public void ScoreUsesSelectedGoal(string mode)
    {
        var game = new Competition(Plan with { Mode = mode, Avoid = true, Ticks = 60, Mirror = false });
        while (!game.Finished) game.Step();
        var red = game.Current.Red;
        Assert.Equal(mode switch { "survival" => red.Living, "territory" => red.Cells,
            _ => red.Totals.Delivered }, red.Points);
        Assert.InRange(red.Cells, 1, 209);
        if (mode == "scarcity") Assert.Equal(36, game.Red.World.Food.Sum(s => s.Quantity));
        if (mode == "evolution") Assert.True(red.Generation > 0);
    }

    [Fact]
    public void InvalidPlansAreRejectedBeforeLoadingModels()
    {
        Assert.Throws<ArgumentException>(() => new Competition(Plan with { Red = "../anything" }));
        Assert.Throws<ArgumentException>(() => new Competition(Plan with { Ticks = 0 }));
        Assert.Throws<ArgumentException>(() => new Competition(Plan with { Seed = -1 }));
    }
}
