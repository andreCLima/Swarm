using System.Globalization;
using System.Text;
using System.Text.Json;
using ArtificialAnts.Runtime;

namespace ArtificialAnts.Server;

public static class BatchExports
{
    public static IResult Download(BatchReport report, string format)
    {
        var name = "swarm-" + report.Id + "." + format;
        return format switch
        {
            "json" => Results.File(JsonSerializer.SerializeToUtf8Bytes(report,
                new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }), "application/json", name),
            "csv" => Results.File(Encoding.UTF8.GetBytes(Csv(report)), "text/csv; charset=utf-8", name),
            "md" => Results.File(Encoding.UTF8.GetBytes(Markdown(report)), "text/markdown; charset=utf-8", name),
            _ => Results.NotFound()
        };
    }

    public static string Csv(BatchReport report)
    {
        var text = new StringBuilder("Batch,Run,Scenario,Map,Seed,Ticks,Initial,Alive,Collected,Delivered,Stock,Energy,AreaPercent,SurvivalPercent,Reward,GeneticDiversity,Seconds,InferenceMs,ConfigHash,MapHash,StateHash,CodeVersion\r\n");
        foreach (var r in report.Results)
        {
            var map = r.Map.Replace("\"", "\"\"");
            text.Append(CultureInfo.InvariantCulture,
                $"{report.Id},{r.RunId},{r.Scenario},\"{map}\",{r.Seed},{report.Plan.Ticks},{r.Initial},{r.Alive},{r.Collected},{r.Delivered},{r.Stock},{r.Energy},{r.Area},{r.Survival},{r.Reward},{r.Diversity},{r.Seconds},{r.InferenceMs},{r.ConfigHash},{r.MapHash},{r.StateHash},{report.CodeVersion}\r\n");
        }
        return text.ToString();
    }

    public static string Markdown(BatchReport report)
    {
        var text = new StringBuilder();
        text.AppendLine("# " + System.Net.WebUtility.HtmlEncode(report.Name))
            .AppendLine().AppendLine($"Lote `{report.Id}` · {report.Started:O} · {report.Status}")
            .AppendLine().AppendLine($"Concluídas {report.Results.Length} de {report.Total} execuções com {report.Plan.Ticks} ticks cada.")
            .AppendLine().AppendLine("Sementes planejadas — " + string.Join(", ", report.Plan.Seeds))
            .AppendLine().AppendLine("Versão do motor — " + report.CodeVersion)
            .AppendLine().AppendLine("## Médias por cenário e mapa").AppendLine()
            .AppendLine("| Mapa | Cenário | N | Coletas | Entregas | Mín. a máx. de entregas | Energia gasta | Área (%) | Sobrevivência (%) |")
            .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var group in report.Results.GroupBy(r => (r.Map, r.Scenario)))
            text.AppendLine(FormattableString.Invariant($"| {group.Key.Map} | {group.Key.Scenario} | {group.Count()} | {group.Average(r => r.Collected):F2} | {group.Average(r => r.Delivered):F2} | {group.Min(r => r.Delivered)} a {group.Max(r => r.Delivered)} | {group.Average(r => r.Energy):F2} | {group.Average(r => r.Area):F2} | {group.Average(r => r.Survival):F2} |"));
        text.AppendLine().AppendLine("Somente execuções concluídas entram nas médias. Confira as sementes, os estoques e as populações antes de comparar. A área é amostrada a cada 20 ticks e a sobrevivência considera as fundadoras.")
            .AppendLine().AppendLine("## Execuções por semente").AppendLine()
            .AppendLine("| Mapa | Cenário | Semente | Iniciais | Vivas | Coletas | Entregas | Estoque final | ID |")
            .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---|");
        foreach (var r in report.Results)
            text.AppendLine($"| {r.Map} | {r.Scenario} | {r.Seed} | {r.Initial} | {r.Alive} | {r.Collected} | {r.Delivered} | {r.Stock} | {r.RunId} |");
        return text.ToString();
    }
}
