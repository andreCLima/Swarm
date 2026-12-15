# Fase 7 — Experimento neural

No [monitor](http://127.0.0.1:5180/), selecione o mapa e inicie **EXP-003 · Neural · 500**. O botão encerra a execução compartilhada após confirmação. O cenário inicial do servidor continua com 100 formigas por regras.

No [painel](http://127.0.0.1:5180/dashboard), filtre por Bifurcação. Escolha as execuções de 500 agentes **Neural** e **Regras**, com semente 123456 e sensores ligados. Compare as entregas no mesmo tick. Consulte também recompensa média, variância, tempo de inferência por lote e intenções individuais.

## Reprodução pela CLI

Na pasta swarm, use um arquivo de saída novo. O comando de treino recusa sobrescrita. Os últimos argumentos são largura e épocas.

```powershell
dotnet run -c Release --project tools/ArtificialAnts.Cli -- train experiments/exp-002.json artifacts/meu-modelo.json 24 60
dotnet run -c Release --project tools/ArtificialAnts.Cli -- simulate experiments/exp-002.json --map maps/double-bridge.json --ticks 1200
dotnet run -c Release --project tools/ArtificialAnts.Cli -- simulate experiments/exp-003.json --map maps/double-bridge.json --ticks 1200
```

## Resultado local

O segundo treino produziu o mesmo arquivo. A perda na grade de validação caiu de 1,99345 para 0,03825. A concordância com os rótulos foi de 99,04%.

| Controle | Coletas | Entregas | Travessias | Ticks/s com SQLite |
|---|---:|---:|---:|---:|
| Regras | 200 | 26 | 386 | 771,60 |
| Neural | 157 | 26 | 371 | 732,69 |

Cada execução processou 600 mil decisões. Os tempos são de uma medição local. Uma semente e um mapa não demonstram superioridade de uma política. A concordância sintética também não mede generalização. Num teste com raios de coleta e detecção iguais a 260 e agentes concentrados no ninho, a rede não coletou no primeiro passo. Treine e avalie novamente se mudar esses parâmetros.

Veja o [ADR-005](adr/ADR-005-Neural.md) para consultar as entradas, o treinamento e os coeficientes de recompensa.
