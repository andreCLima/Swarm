using ArtificialAnts.Core;
using ArtificialAnts.Runtime;

namespace ArtificialAnts.Server;

public sealed class Arena : BackgroundService
{
    private readonly object gate = new();
    private Competition? game;
    private Guid id = Guid.NewGuid();
    private int speed = 1;
    private bool paused = true;
    private string? error;

    public object Read()
    {
        lock (gate)
        {
            game ??= new(new("exp-002", "hybrid", "food", 123456, 1200, true, false));
            var a = game.Red;
            var b = game.Blue;
            return new
            {
                id, speed, paused, error, game.Plan, game.Current, game.Rounds, game.Finished,
                results = game.Results.ToArray(), table = game.Table(), a.Tick,
                world = a.World, secondNest = b.World.Nest,
                red = View(a), blue = View(b)
            };
        }
    }

    private static object View(WorldFrame frame) => new
    {
        frame.Pheromones,
        ants = frame.Ants.Select(a => new { a.Id, a.Position, a.Rotation, a.CarryingFood, a.Stage })
    };

    public IResult Control(HttpRequest request, string action, Guid current, MatchPlan? plan)
    {
        if (request.Headers["X-Swarm-Arena"] != "1") return Results.BadRequest();
        lock (gate)
        {
            if (current != id || game == null) return Results.Conflict();
            if (action == "new" && plan != null)
            {
                try { game = new(plan); }
                catch (ArgumentException e) { return Results.BadRequest(new { error = e.Message }); }
                id = Guid.NewGuid();
                error = null;
                paused = false;
            }
            else if (action == "pause") paused = true;
            else if (action == "play" && !game.Finished && error == null) paused = false;
            else if (action == "step" && paused && !game.Finished && error == null) Advance();
            else if (action is "1" or "5" or "20") speed = int.Parse(action);
            else return Results.BadRequest();
            return Results.Ok(Read());
        }
    }

    private void Advance()
    {
        try
        {
            game!.Step();
            if (game.Finished) paused = true;
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException)
        {
            error = "Partida interrompida. " + e.Message;
            paused = true;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            lock (gate)
                for (int i = 0; !paused && i < speed; i++) Advance();
        }
    }
}
