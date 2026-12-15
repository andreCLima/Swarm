using System.Text.Json;
using ArtificialAnts.Runtime;
using ArtificialAnts.Storage;

namespace ArtificialAnts.Server;

public sealed class ExperimentLab(HistoryStore store, ILogger<ExperimentLab> log) : IHostedService
{
    private readonly Lock gate = new();
    private readonly ExperimentBatch batch = new();
    private BatchReport? current;
    private CancellationTokenSource? stop;
    private Task worker = Task.CompletedTask;
    private bool closing;

    public object Options => batch.Options;

    public Task StartAsync(CancellationToken token) => Task.CompletedTask;

    public async Task StopAsync(CancellationToken token)
    {
        lock (gate)
        {
            closing = true;
            stop?.Cancel();
        }
        await worker.WaitAsync(token);
    }

    public BatchReport Start(BatchRequest request)
    {
        lock (gate)
        {
            if (closing || !worker.IsCompleted) throw new InvalidOperationException("Já existe um lote em andamento.");
            var report = batch.Create(request);
            Publish(report);
            stop?.Dispose();
            stop = new();
            var token = stop.Token;
            worker = Task.Run(() => Process(report, token));
            return report;
        }
    }

    private void Publish(BatchReport report)
    {
        lock (gate)
        {
            if (report.CurrentTick == 0 || report.Status != "running")
                store.SaveBatch(report.Id, JsonSerializer.Serialize(report));
            current = report;
        }
    }

    private void Process(BatchReport report, CancellationToken token)
    {
        string status = "finished";
        string? error = null;
        try
        {
            log.LogInformation("Lote {Batch} iniciado com {Count} execuções", report.Id, report.Total);
            batch.Execute(store, report, Publish, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { status = "cancelled"; }
        catch (Exception e)
        {
            log.LogError(e, "Falha no lote {Batch}", report.Id);
            status = "failed";
            error = "Execução interrompida por erro. Consulte o log do servidor.";
        }
        var final = current! with { Status = status, Finished = DateTimeOffset.UtcNow, Error = error };
        Publish(final);
        log.LogInformation("Lote {Batch} encerrado com estado {Status}", report.Id, status);
    }

    public bool Cancel(string id)
    {
        lock (gate)
        {
            if (current?.Id != id || current.Status != "running") return false;
            stop!.Cancel();
            return true;
        }
    }

    public BatchReport? Find(string id)
    {
        lock (gate)
        {
            if (current?.Id == id) return current;
            if (store.ReadBatch(id) is not { } json) return null;
            var report = JsonSerializer.Deserialize<BatchReport>(json)!;
            return report.Status == "running" ? report with { Status = "interrupted" } : report;
        }
    }
}

public static class LabEndpoints
{
    public static void MapLab(this WebApplication app)
    {
        var group = app.MapGroup("/api/lab");
        group.MapGet("/options", (ExperimentLab lab) => lab.Options);
        group.MapGet("/", (HistoryStore db) => db.BatchList());
        group.MapGet("/{id}", (string id, ExperimentLab lab) =>
            lab.Find(id) is { } report ? Results.Ok(report) : Results.NotFound());
        group.MapPost("/", (HttpRequest http, BatchRequest plan, ExperimentLab lab) =>
        {
            if (http.Headers["X-Swarm-Lab"] != "1" || http.ContentLength is null or > 16384)
                return Results.BadRequest(new { error = "Envie o plano pelo laboratório em até 16 KiB." });
            try
            {
                var report = lab.Start(plan);
                return Results.Accepted("/api/lab/" + report.Id, report);
            }
            catch (ArgumentException e) { return Results.BadRequest(new { error = e.Message }); }
            catch (InvalidOperationException e) { return Results.Conflict(new { error = e.Message }); }
        });
        group.MapPost("/{id}/cancel", (string id, HttpRequest http, ExperimentLab lab) =>
            http.Headers["X-Swarm-Lab"] != "1" ? Results.BadRequest() :
                lab.Cancel(id) ? Results.Accepted() : Results.Conflict());
        group.MapGet("/{id}/export/{format}", (string id, string format, ExperimentLab lab) =>
        {
            if (lab.Find(id) is not { } report) return Results.NotFound();
            return BatchExports.Download(report, format);
        });
    }
}
