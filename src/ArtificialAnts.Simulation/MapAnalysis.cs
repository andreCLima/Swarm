using ArtificialAnts.Core;
using System.Collections.Immutable;
using System.Text.Json;

namespace ArtificialAnts.Simulation;

public static class MapAnalysis
{
    public static int[] Validate(MapDefinition map)
    {
        map.Validate();
        return map.Food.Select(f => Distance(map, f.Cell)).ToArray();
    }

    // A* is a reference for the editor only. Agents cannot consult this search.
    private static int Distance(MapDefinition map, Cell goal)
    {
        var costs = new Dictionary<Cell, int> { [map.Nest] = 0 };
        var open = new PriorityQueue<Cell, int>();
        open.Enqueue(map.Nest, 0);
        while (open.TryDequeue(out var c, out _))
        {
            if (c == goal) return costs[c] * MapDefinition.Size;
            var cost = costs[c] + 1;
            foreach (var n in new Cell[] { new(c.X-1,c.Y), new(c.X+1,c.Y), new(c.X,c.Y-1), new(c.X,c.Y+1) })
            {
                if (!map.Open(n) || costs.GetValueOrDefault(n, int.MaxValue) <= cost) continue;
                costs[n] = cost;
                open.Enqueue(n, cost + Math.Abs(goal.X - n.X) + Math.Abs(goal.Y - n.Y));
            }
        }
        throw new JsonException($"Fonte inacessível na coluna {goal.X+1}, linha {goal.Y+1}. Abra uma passagem.");
    }

    public static MapDefinition Generate(int seed, int width, int height)
    {
        if (width is < 8 or > 48 || height is < 6 or > 32 || seed < 0)
            throw new JsonException("Use uma seed não negativa e dimensões válidas.");
        var random = new SeededRandom((ulong)seed);
        var nest = new Cell(1, height / 2);
        ImmutableArray<Supply> food = [new(new(width-2, 1), 180), new(new(width-2, height-2), 180)];
        var rows = ImmutableArray.CreateBuilder<string>();
        var crossing = 2 + (int)(random.Draw(RandomStream.WorldRandom, 0, 0, 11, 0) % (ulong)(width - 4));
        for (var y = 0; y < height; y++)
        {
            var row = new char[width];
            for (var x = 0; x < width; x++)
            {
                var path = (x <= crossing && y == nest.Y) || (x == crossing && y >= 1 && y <= height-2)
                    || (x >= crossing && (y == 1 || y == height-2));
                var choices = path ? "...ggsp" : ".....ggssmp##~~";
                row[x] = choices[(int)(random.Draw(RandomStream.WorldRandom, y, x, 10, 0) % (ulong)choices.Length)];
            }
            rows.Add(new string(row));
        }
        return new(1, $"Procedural {seed}", seed, rows.ToImmutable(), nest, food,
            [new(1,1), new(.85,1.2), new(.7,1.5), new(.4,2.5), new(.9,1.1)]);
    }
}
