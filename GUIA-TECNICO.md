# Artificial Ant Colony

**Primeira visita?** Abra o [manual ilustrado em PDF](tools/ArtificialAnts.Server/wwwroot/manual/Swarm-v1.pdf) ou clique em **Manual** no monitor. A [versão para navegador](http://127.0.0.1:5180/manual/index.html) usa a porta padrão do projeto.

Laboratório de vida artificial em C# e .NET 10 para estudar comportamento coletivo. O projeto inclui um [painel científico](http://127.0.0.1:5180/dashboard) para comparar até quatro execuções registradas no SQLite.

Consulte o [guia do painel](docs/FASE-05.md) para interpretar as curvas, os mapas de calor e os dados individuais.

## v1.1 — Competição entre dois ninhos

Abra **Competição** no monitor ou [entre na arena](http://127.0.0.1:5180/arena.html) na porta padrão. O [guia ilustrativo das regras](tools/ArtificialAnts.Server/wwwroot/manual/competicao.html) também abre pelo botão **Como jogar**. A arena começa pausada. Clique em **Iniciar** abaixo do mapa para jogar com as opções iniciais. Para mudar o plano, clique em **Iniciar nova competição** no formulário.

- Na **Clareira**, os ninhos têm acesso direto às fontes. Em **Passagens**, há duas barreiras com duas aberturas cada. Cada lado começa com 500 formigas.
- Use **Trocar os lados na volta** para comparar estratégias nas duas posições. As cores identificam os ninhos. O placar de cada partida pertence às cores, e a classificação acompanha as estratégias.
- Em **Campeonato de IA**, cada uma das quatro estratégias enfrenta as outras três nos dois lados. Baixe o JSON antes de trocar de competição ou fechar o servidor. O modo individual conserva seu próprio histórico.

Consulte o [ADR 016](docs/adr/ADR-016-Competicao.md) para as regras de distribuição, a separação dos estados e as limitações. A arena cobre a competição das fases 14 a 20. Predadores e regeneração de recursos permanecem no roteiro futuro.

## Consolidação da v1.0

Consulte a [auditoria dos 22 critérios e os resultados de escala](docs/FASE-13.md). O monitor mostra o custo médio do tick, CPU e memória do servidor e a utilização da GPU do sistema quando disponível. As vistas 2D e 3D medem os quadros desenhados na própria aba.

## Fase 12 — Laboratório de experimentos

No monitor, abra **Experimentos** ou acesse o [laboratório](http://127.0.0.1:5180/lab.html). Selecione cenários, mapas e sementes para criar um lote. Compare as médias por mapa, abra o quadro final em 3D ou baixe o relatório. Consulte o [guia da Fase 12](docs/FASE-12.md) e o [piloto em dois mapas](docs/experiments/phase12.md).

## Testes de navegador com Playwright

A suíte usa Node.js 24, o SDK .NET compatível com net10.0 e o pacote `playwright` 1.57.0, que inclui o executor `playwright/test`. Na raiz de swarm, execute no PowerShell em uma instalação nova com acesso ao npm.

```powershell
npm.cmd install
npm.cmd run browser:install
dotnet build ArtificialAnts.sln -c Release
npm.cmd test
npm.cmd run test:e2e
```

No Windows, se o Chromium do Playwright estiver ausente, a configuração usa o Edge instalado. Nesse caso, pode pular a instalação do Chromium. Para escolher o Edge explicitamente, defina `$env:SWARM_BROWSER = "msedge"` antes de executar a suíte. O navegador de teste usa renderização por software para o WebGL 2.

O Playwright inicia o servidor compilado em Release na máquina local, em porta dinâmica, com o cenário híbrido de 500 formigas e SQLite em memória. O servidor encerra junto com os testes. A suíte verifica a API, o monitor 2D, a câmera e as camadas 3D e a abertura de um quadro pelo histórico. Recompile após alterar o código .NET.

As capturas ficam em `test-results/` até a próxima execução. Em caso de falha, abra o arquivo de rastreamento com `npx playwright show-trace caminho/trace.zip`. Veja exemplos do [monitor 2D](tools/ArtificialAnts.Server/wwwroot/manual/playwright-2d.png) e da [vista 3D](tools/ArtificialAnts.Server/wwwroot/manual/playwright-3d.png) capturados no Edge.

## Animação do README

`tools/demo/record-demo.cjs` grava a disputa da arena e gera `docs/demo-arena.gif`. O script usa o mesmo Playwright dos testes e precisa do [ffmpeg](https://ffmpeg.org/) no PATH. Ele sobe o servidor compilado em Release em porta dinâmica, com SQLite em memória, e não interfere em outro servidor aberto.

```powershell
dotnet build ArtificialAnts.sln -c Release
npm.cmd run demo:record
Copy-Item artifacts\demo\demo-arena.gif docs\demo-arena.gif
```

O padrão reproduz a primeira disputa do README em 3D: mapa Passagens, Regras contra Híbrido, semente 123456, 500 ticks por partida, troca de lados e trilhas vermelhas visíveis. A gravação vai do tick 0 até o placar final. O recorte vai do placar até a linha do tick e é calculado a partir da posição dos elementos da página. O vídeo é acelerado 1,8 vez e convertido em GIF de 600 px, 8 quadros por segundo e 96 cores, com cerca de 4 a 5 MB.

Para mudar a gravação, passe opções depois de `--`, por exemplo `npm.cmd run demo:record -- --view 2d --width 720`. As opções são `--view` (`3d` ou `2d`), `--terrain` (`passages` ou `plain`), `--red`, `--blue`, `--seed`, `--ticks`, `--speed`, `--trails`, `--fast`, `--fps`, `--width`, `--colors` e `--out`. Mantenha o GIF abaixo de 5 MB para o README carregar rápido. A vista 2D gera arquivos maiores. Sem ffmpeg, o script informa onde está o vídeo bruto e o comando de conversão.

## Fase 11 — Visualização 3D

Com o servidor em execução, abra [Vista 3D](http://127.0.0.1:5180/viewer3d.html) pelo monitor ou escolha **Ver em 3D** no histórico. Use um navegador com WebGL 2. O [guia da Fase 11](docs/FASE-11.md) reúne controles, imagens, testes e limites das camadas de observação.

## Fase 10 — Cérebro híbrido e colônia mista

No [monitor local](http://127.0.0.1:5180/), escolha **Híbrido · 500** para usar o Mini-Transformer e a rede neural em cada formiga. **EXP-004 · Colônia mista · 500** divide a população entre três controladores. O [guia da Fase 10](docs/FASE-10.md) explica a comparação entre quatro execuções no painel e reúne os resultados de três sementes.

## Fase 9 — Mini-Transformer

No [monitor local](http://127.0.0.1:5180/), selecione **Mini-Transformer · 500**. Para comparar com **EXP-002 · Regras · 500**, use o mesmo mapa nas duas execuções e abra o [painel](http://127.0.0.1:5180/dashboard). O [guia da Fase 9](docs/FASE-09.md) explica o treino offline, a validação e o piloto no mapa Bifurcação.

## Fase 8 — Evolução

No [monitor local](http://127.0.0.1:5180/), use **EXP-005** para comparar seleção por torneio e sorteio de progenitores. O [guia do experimento](docs/FASE-08.md) descreve a reprodução pela CLI e os resultados. O [painel](http://127.0.0.1:5180/dashboard) mostra as linhagens, a diversidade e os genes de cada formiga.

## Fase 7 — Rede neural

Use **EXP-003 · Neural · 500** no monitor para executar o modelo treinado offline. Compare com **EXP-002 · Regras · 500** no mesmo mapa. O [guia da Fase 7](docs/FASE-07.md) inclui os comandos de treino, a avaliação e as limitações.

## Fase 6 — IA baseada em regras

No monitor, **EXP-002 · Regras · 500** inicia uma execução no mapa selecionado. Ela usa seed 123456, 800 alimentos no ninho, capacidade de 500 e sensores de trilha ligados. A configuração inicial do servidor permanece em 100 formigas.

Para reproduzir o teste de escala com gravação SQLite, execute na raiz de `swarm`:

```powershell
dotnet run -c Release --project tools/ArtificialAnts.Cli -- simulate experiments/exp-002.json --map maps/double-bridge.json --ticks 1200
```

A CLI informa decisões e ticks por segundo durante o laço de simulação, incluindo gravação e snapshots periódicos. No [painel](http://127.0.0.1:5180/dashboard), escolha um indicador de intenção ou inspecione uma formiga. Cada valor conta pedidos no tick amostrado. As coletas e entregas físicas são cumulativas. Consulte a [decisão de arquitetura](docs/adr/ADR-004-RuleBased.md) para interpretar os sensores e as recusas.

## Abrir a colônia no navegador

Na pasta `swarm`, execute `dotnet run --project tools/ArtificialAnts.Server` e abra [o monitor local](http://127.0.0.1:5180). O perfil de desenvolvimento usa a porta 5180. Encerre com Ctrl+C.

Todas as abas controlam uma única execução. Fechar o navegador mantém a simulação ativa. O servidor salva um snapshot ao encerrar normalmente. Ao iniciar de novo, cria uma nova execução. As anteriores ficam no [histórico](http://127.0.0.1:5180/history.html). Mantenha o serviço restrito à máquina local, pois os controles não exigem login.

- Use **Pausar** para habilitar o avanço de um tick. **Reiniciar** restaura as posições da seed original e preserva a velocidade e a pausa.
- A velocidade define quantos passos o servidor tenta executar por intervalo. O Canvas pode pular quadros intermediários. `GET /api/frame` retorna o último estado.
- O cenário inicial contém 100 formigas, três fontes e cinco obstáculos. O mapa mede 960 × 560 unidades. A velocidade padrão é 24 unidades por segundo simulado. O motor rejeita segmentos que cruzam rochas ou saem dos limites e inverte a direção. Formigas podem se sobrepor.
- O monitor inicia o [cenário com trilhas](experiments/trails.json). Folhas verdes sobre as formigas indicam carga. Os recursos são finitos. Ao chegar a zero indivíduos, a execução para e **Reiniciar** começa outra com a mesma seed.
- Para executar a Fase 1 sem ciclo de vida, use `dotnet run --project tools/ArtificialAnts.Server -- --scenario ../../experiments/foundation.json`.

## Fase 4 — Telemetria, histórico e retomada

Use **Salvar snapshot** no monitor ou aguarde o salvamento automático a cada 200 ticks. Em **Histórico**, escolha uma execução e examine os quadros salvos. A barra de tempo consulta a imagem do estado registrado. Para continuar a simulação escolha um snapshot no seletor e clique em **Retomar em nova execução**. A retomada começa pausada e mantém a execução de origem.

A CLI e o servidor usam `artifacts/swarm.db` na raiz da solução. A partir de `swarm/`, execute no PowerShell:

```powershell
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/trails.json --ticks 1000 --map maps/double-bridge.json --db artifacts/demo.db
$runs = dotnet run --no-build --project tools/ArtificialAnts.Cli -- history --db artifacts/demo.db | ConvertFrom-Json
dotnet run --no-build --project tools/ArtificialAnts.Cli -- resume $runs[0].Id --at 400 --ticks 600 --db artifacts/demo.db
```

Compare os hashes finais de `Estado`. Consulte os [intervalos de gravação, métricas e resultados das pontes](docs/FASE-04.md).

## Fase 3 — Feromônios

Selecione **Alimento**, **Ninho** ou **Perigo** para isolar um canal. **Todas** exibe a cor predominante por célula. **Ocultar** só altera a visualização da aba. **Reiniciar sem sensores** zera o estado compartilhado e mantém mapa, seed, depósito e custo. **Reiniciar com sensores** reativa a leitura.

```powershell
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/trails.json --ticks 2000 --seed 123456 --map maps/double-bridge.json
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/trails.json --ticks 2000 --seed 123456 --blind --map maps/double-bridge.json
```

Veja o [modelo e os resultados do piloto](docs/FASE-03.md). Para rodar a versão sem campo, use `--scenario ../../experiments/exp-001.json` no servidor. Esse cenário antigo também elimina o custo de depósito.

## Fase 2.5 — Mapas experimentais

Abra o [editor](http://127.0.0.1:5180/editor.html), escolha um modelo e clique em **Abrir**. Para criar outro cenário, ajuste colunas e linhas antes de clicar em **Novo** ou **Gerar por seed**. Pinte o terreno, mova o ninho e coloque as fontes. Use **Validar rotas** antes de iniciar. O botão **Iniciar neste mapa** reinicia a execução compartilhada. O cenário clássico continua disponível.

**Salvar localmente** mantém uma cópia no navegador. No modo visitante ela é temporária. Use **Exportar JSON** para guardar o arquivo e depois **Importar** para reabri-lo. O servidor inicia com o cenário clássico após encerrar o processo.

```powershell
dotnet run --project tools/ArtificialAnts.Cli -- validate experiments/exp-001.json --map maps/double-bridge.json
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/exp-001.json --ticks 2000 --seed 123456 --map maps/forest.json
```

Compare o hash do mapa e da configuração. Consulte o [guia dos mapas](docs/MAPAS.md) para detalhes da validação e das limitações.

## Experimento preliminar da Fase 2

```powershell
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/exp-001.json --ticks 2000 --seed 123456
```

O esquema 2 exige a seção `Life` além dos campos da versão 1. As taxas e idades simuladas são parâmetros de demonstração acelerada. Consulte as [regras e unidades](docs/FASE-02.md). A comparação científica do EXP-001 depende dos feromônios e do controlador da Fase 6.

## Repetir sem interface

```powershell
dotnet run --project tools/ArtificialAnts.Cli -- simulate experiments/foundation.json --ticks 500 --seed 123456
```

Compare o campo `Estado` das duas execuções no mesmo ambiente. Ele resume o quadro final serializado. Compare também o hash de configuração e a versão do código. Com 100 ms por tick, 500 passos correspondem a 50 segundos simulados.

## Executar localmente

Instale o SDK .NET 10 e execute na pasta que contém `ArtificialAnts.sln`.

```powershell
dotnet restore ArtificialAnts.sln
dotnet build ArtificialAnts.sln -c Release --no-restore
dotnet test ArtificialAnts.sln -c Release --no-build
dotnet run --project tools/ArtificialAnts.Cli -c Release --no-build -- validate experiments/foundation.json
```

O comando `validate` verifica o arquivo sem iniciar uma simulação. Retorna 0 em caso de sucesso, 1 para erro de arquivo ou conteúdo e 2 para argumentos inválidos. Para testar outra seed, acrescente `--seed 7` ao último comando. Essa opção substitui o valor do arquivo somente em memória.

## Configuração v1

Todos os campos de [foundation.json](experiments/foundation.json) são obrigatórios. Respeite maiúsculas e minúsculas. Propriedades desconhecidas e duplicadas são rejeitadas.

| Campo | Significado |
|---|---|
| SchemaVersion | Versão do esquema, igual a 1 |
| Simulation.TickDurationMs | Milissegundos simulados por tick, inteiro positivo |
| Simulation.InitialPopulation | População inicial de zero até NestCapacity |
| Simulation.Seed | Inteiro de 64 bits sem sinal |
| Colony.InitialFood | Unidades iniciais de alimento, inteiro não negativo |
| Colony.NestCapacity | Capacidade populacional, inteiro não negativo |

O log registra seed efetiva, população, duração do tick e SHA-256 do JSON canônico. Para o exemplo sem alterações, o hash começa com `5E9F0673`. Essa identidade verifica a configuração. Os testes do motor comparam posições e orientações após 500 ticks.

## Documentos

- [Especificação funcional](ArtificialAntColony-Spec-v1.0.md)
- [Revisão técnica](docs/REVISAO-TECNICA-V1.0.md)
- [Arquitetura](docs/ARCHITECTURE-V1.0.md)
- [Decisões arquiteturais](docs/adr/)
- [Guia de contribuição](AGENTS.md)
