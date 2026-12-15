using ArtificialAnts.Core;
using ArtificialAnts.Storage;

namespace ArtificialAnts.Dashboard;

public sealed class Trajectory(string id)
{
    public string Id => id;
    public const int Width = 40, Height = 24;
    public List<long> Ticks { get; } = [];
    public Dictionary<string,List<Sample>> Series { get; } = [];
    private readonly List<(long Tick, string Layer, int Cell)> visits = [];
    private readonly HashSet<int> explored = [];
    private Dictionary<long,int> previous = [];
    private long read = -1;

    public void Update(HistoryStore store, long through)
    {
        if (through <= read) return;
        foreach (var sample in store.Samples(id,read,through)) Add(sample);
        var last = Ticks.LastOrDefault(-1L);
        var events = new Queue<LocationEvent>(store.Locations(id,last,through));
        foreach (var frame in store.Frames(id,last,through))
        {
            var current = new Dictionary<long,int>();
            foreach (var ant in frame.Ants)
            {
                var x = Math.Clamp((int)(ant.Position.X * Width / frame.World.Width),0,Width-1);
                var y = Math.Clamp((int)(ant.Position.Y * Height / frame.World.Height),0,Height-1);
                var cell = x + y * Width;
                explored.Add(cell);
                current[ant.Id] = cell;
                visits.Add((frame.Tick,"movement",cell));
            }
            while (events.TryPeek(out var e) && e.Tick <= frame.Tick)
            {
                events.Dequeue();
                if (current.TryGetValue(e.Ant,out var cell) || previous.TryGetValue(e.Ant,out cell))
                    visits.Add((frame.Tick,e.Kind,cell));
            }
            previous = current;
            Ticks.Add(frame.Tick);
            Add(new(frame.Tick,"Area",100d * explored.Count / (Width * Height)));
        }
        read = through;
    }

    private void Add(Sample sample)
    {
        if (!Series.TryGetValue(sample.Name,out var points)) Series[sample.Name] = points = [];
        points.Add(sample);
    }

    public PheromoneFrame Density(long tick, string layer)
    {
        var counts = new int[Width * Height];
        foreach (var visit in visits)
        {
            if (visit.Tick > tick) break;
            if (visit.Layer == layer) counts[visit.Cell]++;
        }
        var peak = Math.Max(1,counts.Max());
        var pixels = new byte[counts.Length * 3];
        for (var i = 0; i < counts.Length; i++)
            pixels[i*3+2] = (byte)Math.Ceiling(255d * counts[i] / peak);
        return new(Width,Height,Convert.ToBase64String(pixels),false,0,0,0,0,0);
    }
}
