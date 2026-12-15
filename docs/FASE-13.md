# Fase 13 — Consolidação e validação da v1.0

Esta etapa complementa as fases 0 a 12. A auditoria cobre os 22 critérios funcionais da seção 45 da [especificação](../ArtificialAntColony-Spec-v1.0.md). Metas de desempenho contínuo, generalização dos modelos e superioridade de uma estratégia exigem experimentos próprios.

## Evidências

A compilação Release de uma cópia limpa do código versionado terminou sem avisos nem erros. Passaram 106 testes, sendo 91 de .NET, 6 de JavaScript e 9 de Playwright. O teste do [painel genético](../tools/ArtificialAnts.Server/wwwroot/manual/playwright-genetica.png) confere a identificação da geração na tabela e na ficha individual.

A tabela identifica as classes e os comportamentos verificáveis em [tests](../tests/). Os arquivos com extensão .cjs ficam na [suíte de navegador](../tests/e2e/).

| Nº | Critério | Evidência |
|---:|---|---|
| 1 | Criar uma colônia | ColonyRunnerTests reproduz o quadro após reiniciar |
| 2 | Executar 500 formigas | ColonyRunnerTests verifica as 500 decisões iniciais e api.spec.cjs confere o quadro |
| 3 | Movimentar | WorldTests reproduz posições e direções |
| 4 | Detectar comida | BrainTests distingue ausência, contato e limite do sensor |
| 5 | Coletar | LifeTests limita a coleta simultânea ao estoque da fonte |
| 6 | Voltar ao ninho | MapTests verifica o retorno pela ponte |
| 7 | Armazenar | LifeTests verifica o balanço de alimento ao longo da coleta |
| 8 | Consumir energia | MapTests compara o custo de caminhar na lama |
| 9 | Morrer | LifeTests verifica a extinção por fome |
| 10 | Nascer | LifeTests exige espaço e alimento e verifica a idade inicial |
| 11 | Depositar feromônio | PheromoneTests verifica canal e instante de publicação |
| 12 | Seguir trilhas | PheromoneTests compara respostas com sensores ligados e desligados |
| 13 | Registrar eventos | HistoryTests reabre o histórico e reproduz os ticks seguintes |
| 14 | Gerar métricas | DashboardTests verifica séries sem duplicação ou zeros indevidos |
| 15 | Reproduzir por semente | LabTests compara hashes de repetições |
| 16 | Comparar experimentos | lab.spec.cjs compara sementes sem alterar o monitor |
| 17 | Visualizar gráficos | performance.spec.cjs troca o indicador e verifica os pontos da curva SVG |
| 18 | Executar sem interface | O ensaio de escala executa a CLI em 12 processos |
| 19 | Executar rede neural | NeuralTests verifica treino e reprodução com recompensas |
| 20 | Executar Transformer | TransformerTests restaura pesos e executa inferência |
| 21 | Visualizar evolução genética | EvolutionTests reproduz gerações e mutações. performance.spec.cjs verifica histograma, curva e indivíduo |
| 22 | Visualizar em 3D | monitor.spec.cjs verifica câmera e camadas. orientation.spec.cjs confere a projeção de um mapa assimétrico |

## Escala do motor

Na raiz do projeto, com .NET 10 e Node.js 24, execute em PowerShell.

```powershell
dotnet build tools/ArtificialAnts.Cli -c Release -o artifacts/benchmark-cli
node experiments/benchmark.mjs
```

Compare o novo arquivo `artifacts/scale.json` com os [dados de referência](experiments/scale.json). O cenário híbrido usa a semente 123456 e o mapa clássico. A população inicial e a capacidade do ninho variam juntas. O estoque inicial permanece fixo. Cada processo aquece o motor por 20 ticks, recria a colônia e mede 300 ticks. As três repetições de cada tamanho produziram o mesmo hash do quadro final e mantiveram a população inicial.

Medianas por coluna em Windows, com SDK 11.0.101 e runtime .NET 10.0.16.

| Formigas | Ticks/s | ms/tick | ms/lote de inferência | Eventos/s | CPU do processo | RAM final (MiB) |
|---:|---:|---:|---:|---:|---:|---:|
| 500 | 482,39 | 2,07 | 0,63 | 235.032 | 8,78% | 63,7 |
| 1.000 | 328,60 | 3,04 | 1,03 | 321.618 | 9,41% | 67,9 |
| 5.000 | 132,78 | 7,53 | 3,47 | 655.911 | 9,57% | 74,2 |
| 10.000 | 69,55 | 14,38 | 7,20 | 687.469 | 8,94% | 101,6 |

A janela curta exclui SQLite e renderização. Outros processos estavam ativos. A RAM representa a memória residente ao fim da janela. O hash cobre o quadro final. O tempo de execução varia entre máquinas e repetições.

## Monitoramento e validação

O [ADR-015](adr/ADR-015-Desempenho.md) detalha a amostragem. A CPU usa a capacidade total dos processadores lógicos disponíveis. A GPU abrange o sistema e pode ficar indisponível. Os tempos médios são do passo do motor e do lote de decisões. A latência de rede fica fora dessas medidas.

O Playwright usa 500 formigas e WebGL por software no Windows. Verifica que há desenho e que congelar a vista 3D zera a taxa de quadros. O ensaio com 10.000 formigas não mede FPS nem garante a mesma velocidade com persistência.

Para repetir as verificações, siga a [instalação do README](../README.md) e execute também `dotnet test ArtificialAnts.sln -c Release --no-build` após compilar. A validação local usou pacotes em cache e o Edge instalado.
