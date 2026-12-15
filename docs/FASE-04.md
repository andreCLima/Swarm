# Fase 4 — Histórico e telemetria

## Como usar o histórico

O [monitor](http://127.0.0.1:5180) salva a execução em SQLite. **Histórico** lista as últimas 100 execuções, inclusive as feitas pela CLI no mesmo banco. Use **Atualizar** para consultar dados mais recentes. O seletor identifica mapa, seed, leitura de feromônios e estado da execução.

A barra de tempo busca o último quadro visual salvo até o tick escolhido. O rótulo informa o tick efetivamente exibido. O seletor de snapshot é independente da barra. **Retomar em nova execução** salva e encerra o mundo ativo, preserva a origem e abre uma cópia pausada. Em caso de encerramento abrupto, use o último snapshot confirmado. O processo interrompido pode continuar listado como em execução.

Na CLI, `history` lista as execuções. `history ID` consulta registros e `resume ID --at 450 --ticks 600` avança 600 passos a partir do último snapshot até 450 inclusive. Omitir `--at` usa o mais recente. Passe `--db caminho` para selecionar outro banco. A pasta padrão é `artifacts/`, ignorada pelo Git. O arquivo é local e cresce com o uso, sem limpeza automática.

## Cadência e precisão

| Registro | Intervalo padrão | Parâmetro do servidor |
|---|---:|---|
| Métricas | 10 ticks | Recording:MetricsEvery |
| Quadro visual | 20 ticks | Recording:VisualEvery |
| Detalhes de depósitos | 100 ticks | Recording:DepositEvery |
| Snapshot completo | 200 ticks | Recording:SnapshotEvery |

Use argumentos como `--Recording:SnapshotEvery 400` após o separador `--` de `dotnet run`. A CLI aceita `--snapshot-every 400` em `simulate`. Os intervalos devem ser positivos. Na retomada, os intervalos gravados acompanham a execução. Pausas, passos manuais, salvamentos explícitos e encerramentos também gravam o estado.

Nascimentos, mortes, coletas, entregas e travessias são registrados individualmente. A contagem de depósitos inclui todos os ticks. Apenas os eventos individuais de depósito são amostrados. A API `GET /api/runs/{id}?from=100&to=200` devolve no intervalo inclusivo os 200 eventos, 200 travessias e 500 valores de métricas mais recentes. A lista de snapshots e o resumo por ponte cobrem a execução inteira.

## Métricas v1

- Population e FoodStored contam indivíduos vivos e unidades disponíveis no ninho no fim do tick. AverageAge usa milissegundos. AverageEnergy usa unidades de energia. As médias ficam ausentes na extinção.
- Births, Deaths, FoodCollected, FoodDelivered, FoodConsumption e FoodLost são acumulados. O consumo inclui refeições e reprodução. Perdas incluem cargas de formigas que morreram.
- EnergyConsumption acumula débitos efetivos, limitados à energia disponível antes das refeições. CollectionEfficiency divide entregas acumuladas pelo total debitado. Com denominador zero, o valor é zero e a qualidade é ZeroDenominator.
- PheromoneDeposits conta emissões. PheromoneConcentration soma os três canais em todas as células. Following conta respostas às trilhas no passo atual.
- UpperCrossings e LowerCrossings contam travessias completas em ambos os sentidos. A detecção reconhece a geometria da Bifurcação de 24 × 14 células. A faixa ocupa as colunas 6 a 17, com linhas livres 4 e 12, contadas a partir de zero. Mapas arbitrários não recebem classificação automática de pontes.

A travessia começa no tick anterior à entrada na faixa e termina ao alcançar a margem oposta. O tempo inclui os passos de entrada e saída. A energia soma os débitos desses mesmos passos. Um retorno à margem de partida ou morte no trajeto cancela a passagem. A carga é observada na saída. A métrica cobre apenas a travessia, excluindo a aproximação e o restante da viagem.

Uma execução retomada herda os acumulados científicos e passagens em curso. As tabelas de eventos e o resumo de travessias da nova execução mostram apenas registros concluídos após a retomada. Para comparar totais, considere essa diferença de janela.

## Piloto na Bifurcação

[Resultados por seed e sentido](experiments/phase4.csv). Foram dez execuções independentes do cenário `experiments/trails.json` com `maps/double-bridge.json`, 100 formigas iniciais, 2.000 ticks e seeds 123456 a 123460, uma execução de cada par com `--blind`. Os totais abaixo somam as cinco seeds. As médias são ponderadas pelo número de travessias de ida completas.

| Leitura | Ponte | Idas | Duração média | Energia média |
|---|---|---:|---:|---:|
| Desligada | Superior | 43 | 30,02 s | 14,11 |
| Desligada | Inferior | 64 | 31,39 s | 14,75 |
| Ligada | Superior | 344 | 21,34 s | 10,03 |
| Ligada | Inferior | 206 | 21,73 s | 10,22 |

A ponte superior recebeu 40,2% das idas sem leitura e 62,5% com leitura. A fração aumentou em quatro dos cinco pares. Uma mesma formiga pode atravessar várias vezes. As duas pontes têm o mesmo comprimento horizontal, mas os acessos diferem. O piloto não estabelece preferência geral pelo caminho mais curto.

## Verificação de retomada

O teste de integração fecha o banco após uma execução de 1.000 ticks, reabre o arquivo, seleciona o snapshot 400 e compara os eventos, travessias e métricas de cada um dos próximos 600 passos. O snapshot completo final deve coincidir byte a byte. O hash Estado da CLI cobre o quadro público. O SHA-256 armazenado em SimulationSnapshot verifica a integridade do conteúdo compactado.
