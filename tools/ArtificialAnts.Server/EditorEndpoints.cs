using ArtificialAnts.Core;
using ArtificialAnts.Simulation;
using System.Text.Json;

namespace ArtificialAnts.Server;

public static class EditorEndpoints
{
    public static void MapEditor(this WebApplication app)
    {
        var catalog = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "maps"), "*.json")
            .OrderBy(path => path).Select(path => MapDefinition.Parse(File.ReadAllText(path))).ToArray();
        app.MapGet("/api/maps", () => catalog);
        app.MapGet("/api/maps/current", (ColonyRunner runner) => Results.Json(new { map = runner.Read().Frame.World.Map }));
        app.MapGet("/api/maps/generate", (int seed, int width, int height) =>
        {
            try { return Results.Ok(MapAnalysis.Generate(seed, width, height)); }
            catch (JsonException e) { return Results.BadRequest(new { error = e.Message }); }
        });
        app.MapPost("/api/maps/{operation}", async (string operation, HttpRequest request, ColonyRunner runner) =>
        {
            if (!request.HasJsonContentType() || request.Headers["X-Swarm-Editor"] != "1" ||
                request.ContentLength is null or > 65536 || operation is not ("validate" or "apply"))
                return Results.BadRequest(new { error = "Envie um mapa JSON de até 64 KiB pelo editor." });
            try
            {
                using var reader = new StreamReader(request.Body);
                var json = await reader.ReadToEndAsync();
                if (json == "null" && operation == "apply")
                {
                    runner.Apply(null);
                    return Results.Ok(new { });
                }
                var map = MapDefinition.Parse(json);
                var distances = MapAnalysis.Validate(map);
                if (operation == "apply") runner.Apply(map);
                return Results.Ok(new { distances, hash = map.Hash });
            }
            catch (Exception e) when (e is JsonException or ArgumentException)
            {
                return Results.BadRequest(new { error = e.Message });
            }
        });
    }
}
