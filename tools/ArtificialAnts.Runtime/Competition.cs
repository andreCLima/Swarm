using ArtificialAnts.Core;
using ArtificialAnts.Simulation;

namespace ArtificialAnts.Runtime;

public sealed record MatchPlan(string Red, string Blue, string Mode, int Seed, int Ticks, bool Mirror, bool Avoid, bool Passages = false);
public sealed record Standing(string Strategy, int Points, int Wins, int Draws, int Played);
public sealed record Score(string Strategy, int Living, int Stock, ColonyTotals Totals, int Cells,
    int Generation, long Points);
public sealed record Round(int Number, Score Red, Score Blue, long Contested);

public sealed class Competition
{
    private static readonly string[] Strategies = ["exp-002", "exp-003", "transformer", "hybrid"];
    private readonly Dictionary<string, ExperimentConfig> configs = new();
    private readonly List<(string Red, string Blue)> schedule = [];
    private readonly List<Round> results = [];
    private readonly HashSet<Cell> redCells = [], blueCells = [];
    private ColonyMatch match;
    private int index;
    public MatchPlan Plan { get; }
    public WorldFrame Red => match.Left;
    public WorldFrame Blue => match.Right;
    public int RoundNumber => index + 1;
    public int Rounds => schedule.Count;
    public bool Finished => results.Count == Rounds;
    public IReadOnlyList<Round> Results => results.AsReadOnly();

    public Competition(MatchPlan plan)
    {
        if (!Strategies.Contains(plan.Red) || !Strategies.Contains(plan.Blue) ||
            plan.Mode is not ("food" or "survival" or "territory" or "scarcity" or "evolution" or "league") ||
            plan.Ticks is < 1 or > 5000 || plan.Seed < 0)
            throw new ArgumentException("Confira as estratégias, o modo, a semente e a duração de 1 a 5.000 ticks.");
        Plan = plan;
        if (plan.Mode == "league")
        {
            for (int i = 0; i < Strategies.Length; i++)
                for (int j = i + 1; j < Strategies.Length; j++)
                    Pair(Strategies[i], Strategies[j], true);
        }
        else if (plan.Mode == "evolution") Pair("exp-005", "exp-005-control", plan.Mirror);
        else Pair(plan.Red, plan.Blue, plan.Mirror);
        foreach (var id in schedule.SelectMany(p => new[] { p.Red, p.Blue }).Distinct())
            configs[id] = ExperimentConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, id + ".json")));
        match = CreateMatch();
    }

    private void Pair(string red, string blue, bool mirror)
    {
        schedule.Add((red, blue));
        if (mirror) schedule.Add((blue, red));
    }

    private ColonyMatch CreateMatch()
    {
        // Keep the random stream attached to each seat for the return leg.
        var (red, blue) = schedule[index];
        ExperimentConfig Seat(string id, ulong offset)
        {
            var config = configs[id];
            return config with { Simulation = new(500, (ulong)Plan.Seed + offset, 100),
                Colony = Plan.Mode == "evolution" ? new(1600, 600) : new(800, 500) };
        }
        var a = Seat(red, 0);
        var b = Seat(blue, 1);
        var quantity = Plan.Mode == "scarcity" ? 12 : 120;
        const string open = "...................";
        const string wall = "......#.....#......";
        MapDefinition map = new(1, Plan.Passages ? "Passagens" : "Clareira", null,
            Plan.Passages ? [wall, wall, open, wall, wall, wall, wall, wall, open, wall, wall]
                : [.. Enumerable.Repeat(open, 11)],
            new(4, 5), [new(new(9, 2), quantity), new(new(9, 5), quantity), new(new(9, 8), quantity)],
            [.. Enumerable.Repeat(new Terrain(1, 1), 5)]);
        var duel = new ColonyMatch(map, new(14, 5), a, b, EngineFactory.Brain(a), EngineFactory.Brain(b), Plan.Avoid);
        redCells.Clear();
        blueCells.Clear();
        Visit(duel.Left, redCells);
        Visit(duel.Right, blueCells);
        return duel;
    }

    private static void Visit(WorldFrame frame, HashSet<Cell> cells)
    {
        foreach (var ant in frame.Ants)
            cells.Add(new((int)(ant.Position.X / MapDefinition.Size), (int)(ant.Position.Y / MapDefinition.Size)));
    }

    private Score Measure(WorldFrame frame, string strategy, int cells) =>
        new(strategy, frame.Ants.Length, frame.World.Nest.FoodStore, frame.Totals, cells,
            frame.Evolution?.Generation ?? 0, Plan.Mode switch
            {
                "survival" => frame.Ants.Length,
                "territory" => cells,
                _ => frame.Totals.Delivered
            });

    public Round Current => new(RoundNumber, Measure(Red, schedule[index].Red, redCells.Count),
        Measure(Blue, schedule[index].Blue, blueCells.Count), match.Contested);

    public void Step()
    {
        if (Finished) return;
        if (Red.Tick == Plan.Ticks)
        {
            index++;
            match = CreateMatch();
        }
        match.Step();
        Visit(Red, redCells);
        Visit(Blue, blueCells);
        if (Red.Tick == Plan.Ticks) results.Add(Current);
    }

    // Score only completed home-and-away pairs. A win earns 3 and a draw earns 1.
    public Standing[] Table()
    {
        if (Rounds == 1 || schedule[0].Red == schedule[0].Blue) return [];
        var table = configs.Keys.ToDictionary(id => id, id => new Standing(id, 0, 0, 0, 0));
        void Award(string id, long difference)
        {
            var s = table[id];
            var win = difference > 0 ? 1 : 0;
            var draw = difference == 0 ? 1 : 0;
            table[id] = new(id, s.Points + 3 * win + draw, s.Wins + win, s.Draws + draw, s.Played + 1);
        }
        for (int i = 1; i < results.Count; i += 2)
        {
            var first = results[i - 1];
            var second = results[i];
            var difference = first.Red.Points + second.Blue.Points - first.Blue.Points - second.Red.Points;
            Award(first.Red.Strategy, difference);
            Award(first.Blue.Strategy, -difference);
        }
        return table.Values.OrderByDescending(s => s.Points).ThenBy(s => s.Strategy, StringComparer.Ordinal).ToArray();
    }
}
