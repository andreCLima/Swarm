# Fase 10 — Planejamento e ação

Execute `dotnet run --project tools/ArtificialAnts.Server` na raiz de swarm. No [monitor](http://127.0.0.1:5180/), escolha o mapa e uma das duas opções. Confirmar a troca encerra a execução compartilhada.

- **Híbrido · 500** usa o [cenário híbrido](../experiments/hybrid.json). Cada formiga recebe um plano do Mini-Transformer a cada dois segundos simulados. A rede neural escolhe uma ação a cada 100 ms. O plano acrescenta quatro pontos à ação preferida.
- **EXP-004 · Colônia mista · 500** usa [três grupos](../experiments/exp-004.json). Os IDs de 1 a 350 seguem regras, de 351 a 450 usam a rede neural e de 451 a 500 usam o Mini-Transformer com o planejador da Fase 9.

No [painel](http://127.0.0.1:5180/dashboard), selecione em A uma execução híbrida e em B, C e D os controles por regras, neural e Mini-Transformer. Ao abrir o painel com uma dessas arquiteturas como execução mais recente, a seleção automática procura as demais pelo mapa, semente, população, tick inicial e sensores. Acompanhe alimentos coletados e entregues. A inspeção individual de A mostra o plano e o tick de origem ou o controlador da colônia mista.

## Piloto no mapa Bifurcação

Cada célula mostra **coletas / entregas** acumuladas em 1.200 ticks. Cada execução durou 120 segundos simulados e começou com 500 formigas e 800 alimentos no ninho. Foram 15 execuções e nove milhões de decisões.

| Controlador | 123456 | 123457 | 123458 | Total |
|---|---:|---:|---:|---:|
| Regras | 200 / 26 | 178 / 29 | 110 / 33 | 488 / 88 |
| Neural | 157 / 26 | 162 / 29 | 109 / 33 | 428 / 88 |
| Mini-Transformer | 200 / 26 | 178 / 29 | 110 / 33 | 488 / 88 |
| Híbrido | 178 / 36 | 139 / 34 | 110 / 40 | 427 / 110 |
| EXP-004 mista | 174 / 26 | 142 / 29 | 126 / 33 | 442 / 88 |

O híbrido entregou 22 unidades a mais que cada controle e coletou 61 a menos que as regras. Uma coleta pode permanecer em trânsito ao fim da janela. O resultado depende do horizonte observado. Três sementes, um mapa e um único ajuste de planejamento limitam a generalização. Consulte os [dados e hashes](experiments/phase10.csv).

## Reprodução no PowerShell

```powershell
dotnet build ArtificialAnts.sln -c Release
dotnet test ArtificialAnts.sln -c Release --no-build
foreach ($seed in 123456,123457,123458) {
    foreach ($name in 'exp-002','exp-003','transformer','hybrid','exp-004') {
        dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- simulate "experiments/$name.json" --map maps/double-bridge.json --ticks 1200 --seed $seed --snapshot-every 307 --db phase10.db
    }
}
```

Para usar esse banco no painel, execute `dotnet run --project tools/ArtificialAnts.Server -- --database ../../phase10.db`. Para testar a retomada, substitua o ID pelo RunId híbrido da semente 123456.

```powershell
dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- resume ID --at 614 --ticks 586 --db phase10.db
```

O piloto reproduziu o hash do tick 1.200 ao retomar no tick 614, entre os planejamentos dos ticks 600 e 620.

## Configuração e métricas

No esquema 7, ajuste `Hybrid.PlanningIntervalTicks` e `Hybrid.PlanBias`. No esquema 8, ajuste `Mix.Rules`, `Mix.Neural` e `Mix.Transformer`. Preserve a soma igual à população inicial. Os cenários incluem os pesos das fases 7 e 9. O [ADR-012](adr/ADR-012-Hybrid.md) explica as decisões de arquitetura.

`HybridInferenceTime` e `MixedInferenceTime` medem os milissegundos gastos no lote completo do tick amostrado, incluindo o planejamento quando realizado. Com amostragem a cada dez ticks, o painel pode omitir os picos de planejamento. Use o tempo total da CLI para comparar a duração completa, incluindo a gravação em SQLite.
