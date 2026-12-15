# Arquitetura do Artificial Ant Colony v1.0

**Status** — Fases 0 a 12 implementadas. A [especificação v1.0](../ArtificialAntColony-Spec-v1.0.md) define o escopo. A [revisão técnica](REVISAO-TECNICA-V1.0.md) registra lacunas e critérios de validação. Consulte as [decisões adotadas](adr/) e o [README](../README.md) para o estado atual. A [consolidação](FASE-13.md) registra as verificações. A seção 1 descreve os projetos atuais. As demais seções preservam as propostas iniciais e devem ser lidas junto dos ADRs.

A extensão da v1.1 usa o serviço Arena, o coordenador Competition no Runtime e ColonyMatch na simulação. O [ADR-016](adr/ADR-016-Competicao.md) registra o protocolo de coleta conjunta.

## 1. Limites dos projetos

Atualização da Fase 1 — O [ADR-010](adr/ADR-010-VisualizacaoWeb2D.md) acrescenta um host local com monitor 2D. A primeira versão usa `SimulationEngine.Step()` e a propriedade `Frame`. Os eventos de `TickResult` entram com a telemetria.

A solução é `swarm/ArtificialAnts.sln`, em C# e .NET 10. Cada seta representa uma referência permitida do projeto consumidor para o projeto utilizado. Os nomes omitem o prefixo `ArtificialAnts.`.

```mermaid
flowchart LR
    Server --> Simulation
    Server --> Runtime
    Server --> Dashboard
    Cli --> Simulation
    Cli --> Core
    Cli --> Runtime
    Runtime --> Storage
    Runtime --> Telemetry
    Simulation --> Core
    AI --> Core
    Runtime --> AI
    Runtime --> Simulation
    Cli --> Training
    Training --> AI
    Training --> Core
    Telemetry --> Core
    Storage --> Core
    Dashboard --> Storage
    Dashboard --> Core
    Web[2D e 3D] -. HTTP .-> Server

```

| Projeto | Responsabilidade | Limite |
|---|---|---|
| Core | Tipos de domínio, regras locais, configurações e interfaces compartilhadas | Sem SQLite, relógio do sistema, rede ou renderização |
| Simulation | Possui o mundo mutável, avança o tempo e resolve ações | Recebe cérebros por interface |
| AI | Transforma observações em intenções | Sem acesso ao mundo mutável |
| Training | Treina offline e exporta modelos versionados | Fora da execução de referência |
| Telemetry | Agrega eventos e calcula métricas | Entrega lotes por uma interface do Core |
| Storage | Implementa escrita e consultas em SQLite | Isola transações, versões e migrações |
| Dashboard | Blazor Server e MudBlazor para análise e acompanhamento | Consulta projeções somente leitura |
| Runtime | Monta o motor, registra execuções e mede desempenho | Compartilhado entre CLI e servidor |
| Server | Hospeda Blazor, APIs e laboratório | Publica quadros e controla a execução |
| Server/wwwroot | Exibe quadros salvos ou publicados | Sem execução de ticks |
| Cli | Monta dependências, valida entradas e conduz a execução | Sem regras científicas |

CLI, Runtime e Server ficam em `tools/`, os demais projetos em `src/` e os testes em `tests/`. As vistas compartilham as coordenadas do motor. O [ADR-015](adr/ADR-015-Desempenho.md) descreve os contadores de desempenho.

## 2. Configuração e identidade

Começar com um subconjunto da §30. Exemplo para o cenário inicial, com valores ilustrativos de estoque e capacidade.

```json
{
  "SchemaVersion": 1,
  "Simulation": {
    "TickDurationMs": 100,
    "InitialPopulation": 100,
    "Seed": 123456
  },
  "Colony": {
    "InitialFood": 1000,
    "NestCapacity": 1000
  }
}
```

Validar antes de criar o mundo. Exigir versão conhecida, duração positiva em milissegundos inteiros, seed explícita sem sinal, estoque não negativo e população inicial entre zero e a capacidade inclusive. Rejeitar campos desconhecidos com o caminho da propriedade. Adicionar as seções de energia, feromônio, cérebro, evolução e recompensa nas fases correspondentes.

O arquivo fornece a base. Sobrescritas explícitas da CLI prevalecem. Materializar os padrões e salvar o JSON efetivo em UTF-8, com chaves ordenadas ordinalmente, sem espaços extras e com representação numérica invariável e versionada. Calcular `ConfigurationHash` com SHA-256 desses bytes. Manter velocidade de apresentação e frequência de atualização da tela fora da configuração científica.

Cada execução tem um `RunId` próprio. `ExperimentId` agrupa repetições do mesmo protocolo. Registrar início UTC, versão do código, runtime, plataforma, versão do gerador aleatório, duração solicitada em ticks, hash do mapa e identificadores dos modelos e pesos utilizados. Guardar os artefatos ou referências verificáveis para recuperá-los.

## 3. Modelo de domínio

| Tipo | Dados e regras |
|---|---|
| World | Tick concluído, mapa, obstáculos, fontes, colônias, campo de feromônios e próximo ID. IDs crescentes sem reutilização. |
| Ant | ID, colônia, posição, orientação, idade, saúde, energia, carga, estágio de vida, comportamento, cérebro, memória e perfil genético. |
| Colony | Ninho, contadores e população derivada dos indivíduos vivos. Consulta o saldo de seu ninho. |
| Nest | Posição, capacidade populacional, vagas juvenis e saldo físico de alimento. |
| FoodSource | ID, posição, quantidade disponível, capacidade e valor nutricional. Regeneração desativada na v1.0. |
| PheromoneField | Grades independentes para `FoodTrail`, `NestTrail` e `DangerTrail`. Converte coordenadas contínuas em células. |

Proposta inicial para a Fase 1 — Usar coordenadas 2D contínuas em unidades de mundo, ângulos em radianos a partir de +X no sentido anti-horário e velocidades em unidades por segundo simulado. Rejeitar movimentos cujo segmento saia do mapa ou atravesse obstáculo. Permitir sobreposição entre formigas no primeiro modelo e documentar essa simplificação nos resultados.

Separar estágio de vida, comportamento observado e ação solicitada. Por exemplo, uma adulta em busca de alimento pode pedir coleta, perder a disputa e continuar procurando. Apenas o motor altera a carga.

## 4. Contratos propostos

Os trechos C# descrevem assinaturas para as respectivas fases. Os DTOs de fronteira pertencem ao Core. Coleções publicadas precisam de cópia independente ou armazenamento imutável.

```csharp
public readonly record struct Position(double X, double Y);
public enum ActionKind { MoveForward, TurnLeft, TurnRight, Stop,
    PickupFood, DropFood, DepositPheromone, Rest }
public enum TrailKind { FoodTrail, NestTrail, DangerTrail }
public enum RandomStream { WorldRandom, GeneticsRandom, BrainRandom,
    FoodRandom, EventRandom }

public interface IRandomSource
{
    ulong Draw(RandomStream stream, long tick, long entityId,
               uint purpose, uint drawIndex);
}

public sealed record SensorFrame(
    long Tick, long AntId, int SchemaVersion,
    ReadOnlyMemory<float> Values, ReadOnlyMemory<bool> Present);
public sealed record Intent(long AntId, ActionKind Action,
    long? TargetId = null, TrailKind? Trail = null);
public interface IBrain
{
    Intent Decide(SensorFrame frame, IRandomSource random);
}
public interface IBatchBrain
{
    IReadOnlyList<Intent> DecideBatch(
        IReadOnlyList<SensorFrame> frames, IRandomSource random);
}
```

O esquema de sensores segue a ordem da §8. Registrar nome, unidade, faixa, transformação, custo e teste de cada entrada. `Present=false` distingue fonte ausente de distância zero. Conferir versão, comprimento e finitude antes da inferência. O motor fornece somente o fluxo aleatório autorizado ao cérebro. Cada instância com memória pertence a um agente ou mantém estado indexado por ID.

Conferir correspondência de IDs na saída em lote. Ausências, duplicações ou ações desconhecidas invalidam a execução. Uma intenção válida sem recurso disponível gera recusa física registrada. `PickupFood` exige alvo e `DepositPheromone` exige canal. Velocidade, custo e quantidade depositada vêm da configuração e das regras do motor.

```csharp
public sealed record SimEvent(long Tick, int Sequence, string Kind,
    long? AntId, int SchemaVersion, string PayloadJson);
public sealed record TickResult(long Tick, IReadOnlyList<SimEvent> Events);
public sealed record Snapshot(long Tick, int SchemaVersion,
    string ConfigurationHash, ReadOnlyMemory<byte> State);
public sealed record MetricSample(long Tick, string Name, int Version,
    double Value, string Unit, string Quality);

public interface ISimulation
{
    TickResult Step();
    Snapshot Capture();
    void Restore(Snapshot snapshot);
}
public interface IExperimentWriter
{
    void Commit(Guid runId, TickResult result,
        IReadOnlyList<MetricSample> samples, Snapshot? snapshot);
}
public interface IExperimentReader
{
    Snapshot? LatestAtOrBefore(Guid runId, long tick);
    IEnumerable<MetricSample> ReadMetrics(Guid runId, long from, long to);
}
```

`SimulationEngine` implementa `ISimulation`. Introduzir `Step` na Fase 1 e os contratos de captura e restauração na Fase 4. A consulta de métricas inclui os dois extremos. A implementação pode agrupar gravações em transações, preservando a ordem e informando o último tick confirmado.

## 5. Transição de estado

O estado inicial é S₀. Uma chamada a `Step()` transforma Sₜ em Sₜ₊₁. O tempo simulado em milissegundos é o produto verificado do tick concluído pela duração configurada. Pausa e aceleração controlam a frequência das chamadas.

```mermaid
flowchart TD
    A[Estado S t] --> B[Observar agentes elegíveis]
    B --> C[Coletar uma intenção por agente]
    C --> D[Validar e resolver disputas]
    D --> E[Aplicar ações e custos]
    E --> F[Atualizar vida e reprodução]
    F --> G[Atualizar campos de feromônio]
    G --> H[Confirmar estado e eventos do tick t+1]
    H --> I[Agregar métricas e publicar projeções]
```

1. Sensores e cérebros leem a mesma visão de Sₜ. Um recém-nascido só pode agir a partir do próximo ciclo elegível.
2. Validar alcance, capacidade de carga, energia e alvo contra Sₜ. Agrupar demandas concorrentes por recurso. Reservar quantidades antes de modificar saldos.
3. Para cada fonte, ordenar candidatos pela chave aleatória de desempate e depois pelo ID. Usar `FoodRandom`, tick de origem, ID da formiga, finalidade fixa de disputa e índice zero. Cada formiga disputa uma única fonte por tick. Atender enquanto houver unidades inteiras disponíveis.
4. Aplicar efeitos em ordem canônica de ID. Proposta inicial para recusas físicas — cobrar apenas metabolismo basal. Registrar motivo e custo. Alimento entregue fica disponível ao processamento da colônia neste ciclo.
5. Aplicar metabolismo, risco de morte, consumo e nascimentos nessa ordem. Energia zero inicia risco. Limitar nascimentos pelas vagas livres e pelos recursos restantes.
6. Somar depósitos, difundir usando uma grade auxiliar e evaporar. O resultado só é percebido na próxima leitura.
7. Publicar eventos ordenados por etapa, entidade e índice local. Atribuir sequência crescente no tick de destino. Se uma regra falhar, interromper a execução sem publicar um estado parcial.

**Exemplo verificável** — A fonte 8 possui uma unidade. As formigas 3 e 7 chegam vazias e no alcance. Com chaves 91 e 24, a 7 recebe a unidade. O saldo final é zero, a 3 permanece vazia e há um único `FoodCollected`. Inverter a ordem de entrada deve produzir o mesmo resultado.

## 6. Determinismo e retomada

Proposta de referência para o primeiro gerador — Usar SHA-256 sobre a concatenação binária de seed, fluxo, tick, entidade, finalidade e índice, nessa ordem. Usar larguras de 8, 4, 8, 8, 4 e 4 bytes em little-endian e interpretar os primeiros oito bytes do digest como inteiro sem sinal em little-endian. Fixar os IDs de fluxo de 0 a 4 na ordem declarada e versionar o catálogo de finalidades. Medir custo antes de adotar outro algoritmo.

Começar com execução sequencial. Paralelizar primeiro observações e decisões independentes. Manter ordem fixa nas reduções numéricas. Comparar o hash do estado canônico por tick no mesmo ambiente de referência, excluindo IDs de execução, timestamps e latência. Ordenar entidades por ID e incluir tudo que afeta o futuro. Para outros ambientes, documentar tolerâncias por grandeza antes de alegar equivalência. Contagens, ações e IDs têm comparação exata.

Um snapshot inclui mundo, grades, memórias, estratégia vigente, IDs futuros, configuração efetiva, seed, algoritmo e estado aleatório adicional se houver, acumuladores de métricas e intervenções pendentes. Vincular pesos imutáveis por hash. Salvar também pesos mutáveis e estado do otimizador se houver aprendizado durante a execução. Validar versão, integridade e compatibilidade antes de substituir o estado em memória.

### Vetor de teste do gerador

Reservar a finalidade `1` de `FoodRandom` para a disputa por alimento. Para seed `123456`, fluxo `3`, tick `0`, entidade `7`, finalidade `1` e índice `0`, a entrada tem 36 bytes e a saída esperada é `0x9F0B42F6F6E27D70`. Usar esse caso para detectar mudanças de ordem ou largura dos campos. As chaves 91 e 24 da seção 5 são valores injetados em um teste isolado do árbitro.

## 7. Eventos, métricas e persistência

Exemplo de carga de evento `FoodCollected` v1 para o envelope da seção 4.

```json
{"sourceId":8,"quantity":1,"remaining":0}
```

Emitir `FoodDelivered` após crédito no ninho, `AntBorn` após admissão e `AntDied` uma vez por morte. `BrainDecision` descreve a intenção. Registrar o resultado físico separadamente. Agregar antes da amostragem de detalhes. Falha de gravação científica interrompe o avanço e marca a execução como incompleta. Quadros de visualização podem ser descartados sob carga.

O coordenador da CLI recebe o resultado de cada passo, aguarda a agregação em Telemetry e combina a captura do motor com os acumuladores da mesma fronteira de tick. Na retomada, restaurar ambos antes da próxima chamada a `Step()`. Se já houver dados confirmados após o snapshot escolhido, abrir outro `RunId` com referência à execução de origem e ao tick de retomada para preservar o histórico.

### Esquema lógico inicial do SQLite

| Tabela | Chave | Conteúdo essencial |
|---|---|---|
| Experiment | ExperimentId | Protocolo e versão |
| ExperimentRun | RunId | ExperimentId, manifesto, status, último tick confirmado |
| ExperimentConfiguration | RunId | JSON efetivo, hash, versão |
| SimulationEvent | RunId, Tick, Sequence | Tipo, agente opcional, versão, carga |
| MetricSample | RunId, Tick, Name, Version | Valor, unidade, qualidade |
| SimulationSnapshot | RunId, Tick | Versão, hash de integridade, estado serializado |
| VisualFrame | RunId, Tick | Projeção amostrada, versão |

Usar chaves estrangeiras para vincular os dados à execução. `ColonySnapshot` e `AntSnapshot` são partes do estado serializado inicialmente. Acrescentar `BrainDecision`, `Generation` e `GeneticSnapshot` como projeções consultáveis nas fases correspondentes. Indexar eventos por execução, tipo e tick. Confirmar dados e marcador de progresso na mesma transação.

### Primeiras métricas

| Métrica | Definição proposta |
|---|---|
| Population | Indivíduos vivos no fim do tick, incluindo juvenis |
| FoodStored | Unidades no ninho no fim do tick |
| FoodDelivered | Soma de unidades creditadas no intervalo (início, fim] |
| EnergyConsumption | Soma dos custos efetivamente debitados no mesmo intervalo, sem subtrair recuperação |
| CollectionEfficiency | FoodDelivered / EnergyConsumption, em unidades de alimento por unidade de energia |

Na fórmula da §24, `EnergySpent` corresponde a `EnergyConsumption`. Denominador zero produz valor zero com qualidade `ZeroDenominator`. Dado ausente permanece ausente. Manter medições de CPU, FPS e latência separadas do estado científico.

## 8. Entregas e verificação

| Fase | Evidência esperada |
|---|---|
| 0 | Solução, configuração validada, logs, CI, testes reais de configuração e referências. Registrar ADR-001 a ADR-003 em `docs/adr/`. |
| 1–3 | Movimento sem gráficos, disputas reproduzíveis, balanço de recursos e testes do campo. Usar ações prescritas no cenário preliminar. |
| 4–6 | Persistência e retomada, painel somente leitura, EXP-001 completo e EXP-002 com 500 agentes. |
| 7–10 | Treino offline, inferência em lote, evolução, Mini-Transformer e híbrido. O planejador converte estratégia em intenções sujeitas às mesmas regras físicas. |
| 11–12 | Visualização 3D por projeções, execução em lote, exportação e comparação dos seis experimentos. |

Registrar os demais ADRs da §44 antes das escolhas correspondentes. Para a Fase 0, executar a partir de `swarm/` após a criação da solução.

```powershell
dotnet build ArtificialAnts.sln
dotnet test ArtificialAnts.sln --no-build
```

Na Fase 4, adicionar um teste contínuo de 1.000 ticks contra duas etapas de 400 e 600 ticks com restauração em uma instância nova. Comparar o primeiro tick divergente, eventos e métricas científicas. Repetir com velocidades de apresentação diferentes e com o painel desconectado. A aprovação exige também a lista de conclusão da §43 da especificação.
