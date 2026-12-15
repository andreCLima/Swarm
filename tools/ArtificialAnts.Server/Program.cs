using ArtificialAnts.Core;
using ArtificialAnts.Server;
using ArtificialAnts.Storage;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMudServices();
builder.Logging.ClearProviders().AddConsole();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
var configPath = builder.Configuration["scenario"] ?? Path.Combine(AppContext.BaseDirectory, "trails.json");
builder.Services.AddSingleton(ExperimentConfig.Parse(File.ReadAllText(configPath)));
builder.Services.AddSingleton(_ => new HistoryStore(builder.Configuration["database"] ?? HistoryStore.DefaultPath()));
builder.Services.AddSingleton(builder.Configuration.GetSection("Recording").Get<RecordingOptions>() ?? new());
builder.Services.AddSingleton<ExperimentLab>();
builder.Services.AddHostedService(services => services.GetRequiredService<ExperimentLab>());
builder.Services.AddSingleton<ColonyRunner>();
builder.Services.AddHostedService(services => services.GetRequiredService<ColonyRunner>());
builder.Services.AddSingleton<PerformanceMonitor>();
builder.Services.AddHostedService(services => services.GetRequiredService<PerformanceMonitor>());
builder.Services.AddSingleton<Arena>();
builder.Services.AddHostedService(services => services.GetRequiredService<Arena>());
var app = builder.Build();
app.UseStaticFiles();
app.MapStaticAssets();
app.UseAntiforgery();
app.MapGet("/api/performance", (PerformanceMonitor monitor) => monitor.Latest is { } sample ? Results.Ok(sample) : Results.NoContent());
app.MapGet("/api/frame", (ColonyRunner runner) => runner.Read());
app.MapGet("/api/arena", (Arena arena) => arena.Read());
app.MapPost("/api/arena/{current:guid}/{action}", (Arena arena, HttpRequest request, string action,
    Guid current, ArtificialAnts.Runtime.MatchPlan? plan) => arena.Control(request, action, current, plan));
app.MapEditor();
app.MapLab();
app.MapGet("/api/runs",(HistoryStore db) => db.Runs());
app.MapGet("/api/runs/{id}",(HistoryStore db,string id,long? from,long? to) =>
    db.Details(id,from ?? 0,to ?? long.MaxValue));
app.MapGet("/api/runs/{id}/frame/{tick:long}",(HistoryStore db,string id,long tick) =>
    db.Visual(id,tick) is { } frame ? Results.Ok(frame) : Results.NotFound());
app.MapPost("/api/runs/{id}/resume/{tick:long}",(HttpRequest request,ColonyRunner runner,string id,long tick) =>
{
    if (request.Headers["X-Swarm-History"] != "1") return Results.BadRequest();
    try
    {
        runner.Resume(id,tick);
        return Results.Ok(new { run = runner.Read().RunId });
    }
    catch (Exception error) when (error is InvalidDataException or ArgumentException or System.Text.Json.JsonException)
    {
        return Results.BadRequest(new { error = error.Message });
    }
});
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
