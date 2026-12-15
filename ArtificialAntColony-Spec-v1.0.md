# Artificial Ant Colony — Especificação Técnica v1.0

**Status:** Draft técnico para implementação  
**Versão:** 1.0  
**Formato:** Markdown estruturado para leitura humana e execução assistida por IA  
**Linguagem principal:** C#  
**Runtime alvo:** .NET 10  
**Visualização:** 3D, desacoplada do núcleo de simulação  
**Dashboard:** Blazor Server + MudBlazor  
**Persistência inicial:** SQLite  
**Objetivo central:** estudar comportamento emergente, aprendizagem e evolução de uma colônia artificial formada por agentes com diferentes arquiteturas de IA.

---

## 0. Como este documento deve ser usado por uma IA

Este documento é a **fonte de verdade funcional e arquitetural** da versão 1.0.

Uma IA implementadora deve:

1. Ler este documento antes de alterar o código.
2. Implementar somente o escopo da etapa atualmente autorizada.
3. Não antecipar funcionalidades de etapas posteriores sem solicitação explícita.
4. Preservar as interfaces públicas já definidas.
5. Não acoplar `Core`, `Simulation`, `AI`, `Telemetry` e `Visualization`.
6. Criar testes antes ou junto da implementação de cada subsistema crítico.
7. Não esconder regras de simulação dentro da camada gráfica.
8. Registrar decisões arquiteturais relevantes em `docs/adr/`.
9. Evitar valores mágicos: regras configuráveis devem estar em objetos de configuração.
10. Toda execução experimental deve possuir uma `Seed` reproduzível.
11. Toda alteração deve deixar o projeto compilando e os testes passando.
12. Não substituir uma implementação científica por uma heurística sem documentar explicitamente a simplificação.
13. Não afirmar que um comportamento é "emergente" apenas porque apareceu uma vez; resultados precisam ser reproduzíveis em múltiplas seeds.

### Regra de implementação

Para cada etapa:

```text
ESPECIFICAÇÃO
    ↓
MODELOS
    ↓
INTERFACES
    ↓
TESTES
    ↓
IMPLEMENTAÇÃO
    ↓
INTEGRAÇÃO
    ↓
EXPERIMENTO CONTROLADO
    ↓
TELEMETRIA
```

---

# 1. Visão do projeto

O Artificial Ant Colony será um laboratório de vida artificial em que uma ou mais colônias vivem em um ambiente simulado.

Cada agente possui:

- corpo;
- posição;
- orientação;
- energia;
- idade;
- saúde;
- sensores;
- memória;
- genética;
- tipo de cérebro;
- estado comportamental;
- capacidade de executar ações.

A colônia possui:

- ninho;
- estoque de alimento;
- população;
- regras de reprodução;
- consumo;
- mortalidade;
- estrutura social;
- estatísticas.

O ambiente possui:

- terreno;
- obstáculos;
- fontes de alimento;
- água/opcional;
- feromônios;
- outros objetos;
- passagem de tempo.

O sistema deve permitir comparar:

1. agentes baseados em regras;
2. agentes controlados por redes neurais;
3. agentes com modelos Transformer/LLM pequenos;
4. populações híbridas;
5. populações sujeitas a evolução.

---

# 2. Objetivos científicos/experimentais

## 2.1 Objetivo principal

Investigar se comportamentos coletivos semelhantes aos observados em colônias reais podem surgir a partir de:

- regras locais;
- aprendizagem individual;
- memória;
- comunicação por feromônio;
- seleção;
- mutação;
- competição por recursos;
- diferentes arquiteturas de IA.

## 2.2 Perguntas que o sistema deve permitir investigar

- Uma população baseada apenas em regras consegue formar trilhas eficientes?
- Uma rede neural aprende estratégias que não foram explicitamente programadas?
- Uma LLM pequena produz decisões de maior nível diferentes das redes neurais?
- A evolução altera características comportamentais?
- A especialização surge sem classes explícitas?
- A diversidade comportamental aumenta ou diminui ao longo das gerações?
- Colônias com cérebros híbridos apresentam comportamentos coletivos diferentes?
- Qual é o custo computacional de cada arquitetura?
- Mudanças ambientais alteram a estratégia da colônia?
- Populações diferentes convergem para estratégias semelhantes?

---

# 3. Princípios arquiteturais

## 3.1 Separação obrigatória

```text
Ants.Core
    ↓
Ants.Simulation
    ↓
Ants.AI
    ↓
Ants.Telemetry
    ↓
Ants.Storage
    ↓
Ants.Visualization / Dashboard
```

A direção das dependências deve ser controlada.

O núcleo **não pode depender do motor 3D**.

A IA **não pode conhecer detalhes de renderização**.

O dashboard **não pode alterar diretamente o estado interno da simulação**.

---

# 4. Estrutura da solução

```text
ArtificialAnts.sln

src/
├── ArtificialAnts.Core/
├── ArtificialAnts.Simulation/
├── ArtificialAnts.AI/
├── ArtificialAnts.Training/
├── ArtificialAnts.Telemetry/
├── ArtificialAnts.Storage/
├── ArtificialAnts.Visualization/
└── ArtificialAnts.Dashboard/

tests/
├── ArtificialAnts.Core.Tests/
├── ArtificialAnts.Simulation.Tests/
├── ArtificialAnts.AI.Tests/
├── ArtificialAnts.Training.Tests/
└── ArtificialAnts.Telemetry.Tests/

docs/
├── architecture/
├── experiments/
├── adr/
└── metrics/

tools/
└── ArtificialAnts.Cli/
```

---

# 5. Modelo conceitual do mundo

O mundo é discreto no tempo e contínuo no espaço.

## 5.1 Tick

A simulação possui um relógio próprio:

```text
SimulationTime
Tick
DeltaTime
```

O tempo visual não deve determinar o tempo científico.

Exemplo:

```text
1 tick = 100 ms simulados
```

Isso deve ser configurável.

A simulação deve poder executar:

```text
1x
10x
100x
1000x
```

sem alterar o resultado matemático de uma mesma seed.

---

# 6. Entidades principais

## 6.1 Ant

```csharp
Ant
├── Id
├── ColonyId
├── Age
├── LifeExpectancy
├── Energy
├── Health
├── Position
├── Rotation
├── State
├── BrainType
├── Genetics
├── Memory
├── CarryingFood
└── Sensors
```

## 6.2 Colony

```csharp
Colony
├── Id
├── Nest
├── Population
├── FoodStore
├── EnergyStore
├── BirthCount
├── DeathCount
├── Generation
└── Genetics
```

## 6.3 Nest

```text
Position
Capacity
FoodStore
Egg/juvenile capacity
```

## 6.4 FoodSource

```text
Id
Position
AvailableQuantity
RegenerationRate
NutritionValue
MaxCapacity
```

## 6.5 PheromoneField

O campo de feromônio deve ser uma estrutura própria.

Tipos iniciais:

```text
FoodTrail
NestTrail
DangerTrail
```

O sistema deve suportar:

```text
deposit()
detect()
diffuse()
evaporate()
```

---

# 7. Estados da formiga

A primeira versão deve possuir:

```text
Idle
Exploring
SearchingFood
ApproachingFood
CollectingFood
ReturningToNest
DepositingFood
FollowingPheromone
AvoidingObstacle
Resting
Dead
```

Estados não devem ser confundidos com decisões da IA.

A IA decide ações/intenção; o sistema físico valida e executa essas ações.

---

# 8. Sensores

Sensores devem retornar dados normalizados sempre que possível.

## Sensores iniciais

```text
FoodDistance
FoodDirection
PheromoneLeft
PheromoneCenter
PheromoneRight
NestDistance
NestDirection
ObstacleFront
ObstacleLeft
ObstacleRight
NearbyAntCount
Energy
Age
CarryingFood
```

Cada sensor deve ter:

- nome;
- tipo;
- intervalo;
- custo computacional;
- valor normalizado;
- testes.

---

# 9. Ações

Ações iniciais:

```text
MoveForward
TurnLeft
TurnRight
Stop
PickupFood
DropFood
DepositPheromone
Rest
```

As ações devem possuir uma camada de validação.

Exemplo:

```text
PickupFood
    ↓
há alimento?
    ↓ sim
formiga não está carregando?
    ↓ sim
executar
```

A IA nunca deve conseguir violar as regras físicas.

---

# 10. Energia

Toda ação relevante possui custo energético.

Exemplo conceitual:

```text
repouso       → custo baixo
andar         → custo médio
correr        → custo alto
carregar      → custo adicional
```

Os valores devem ser configuráveis.

Quando a energia chega a zero, o agente deve entrar em estado de risco e posteriormente poder morrer.

---

# 11. Ciclo de vida

Estados:

```text
Egg/Juvenile
    ↓
Young
    ↓
Adult
    ↓
Aged
    ↓
Dead
```

A expectativa de vida deve ser probabilística.

Não fazer:

```csharp
if (age == 80) Die();
```

Preferir uma função de risco configurável.

A idade pode afetar:

- velocidade;
- sensores;
- energia;
- aprendizagem;
- reprodução;
- risco de morte.

---

# 12. Reprodução

A reprodução ocorre no contexto da colônia.

Variáveis:

```text
FoodStore
Population
NestCapacity
ColonyHealth
ReproductionRate
```

A regra inicial deve impedir crescimento ilimitado.

Modelo conceitual:

```text
FoodStore suficiente
    +
capacidade do ninho
    +
condições reprodutivas
    ↓
nascimento
```

O nascimento deve gerar um evento:

```text
AntBorn
```

---

# 13. Genética

Cada formiga possui um `GeneticProfile`.

Características iniciais:

```text
Exploration
FoodPreference
PheromoneSensitivity
Speed
EnergyEfficiency
MemoryCapacity
RiskTolerance
Sociality
Persistence
SensorRange
```

Cada gene deve ter:

```text
Value
Min
Max
MutationRate
```

## Herança

A nova formiga recebe uma combinação dos progenitores com pequenas mutações.

Não criar evolução como alteração direta do código.

A evolução deve ocorrer exclusivamente através de dados genéticos.

---

# 14. IA baseada em regras

É o grupo de controle.

Exemplo conceitual:

```text
SE carregando alimento
    retornar ao ninho

SENÃO SE alimento detectado
    aproximar

SENÃO SE feromônio forte
    seguir

SENÃO
    explorar
```

Esse cérebro deve ser determinístico.

Objetivo:

- servir como baseline;
- consumir poucos recursos;
- permitir comparação com NN e LLM.

---

# 15. Rede Neural

A primeira rede neural deve ser pequena.

Arquitetura inicial sugerida:

```text
Input
  ↓
32–64 sensores/features
  ↓
Dense 128
  ↓
ReLU/GELU
  ↓
Dense 128
  ↓
ReLU/GELU
  ↓
Action Head
```

A quantidade exata deve ser configurável.

A saída deve representar ações, por exemplo:

```text
forward
turn
pickup
pheromone
rest
```

A rede deve suportar inferência em batch.

---

# 16. Aprendizado por reforço

O agente recebe:

```text
State
Action
Reward
NextState
Done
```

Recompensas iniciais devem ser pequenas e explícitas.

Exemplo:

```text
comida encontrada       +10
comida entregue         +20
movimento útil           +pequeno valor
energia desperdiçada     -pequeno valor
morte                    -10
```

Os valores são parâmetros experimentais e não verdades biológicas.

Toda função de recompensa deve ser registrada no experimento.

---

# 17. Mini-Transformer / LLM

A LLM deve ser tratada como um cérebro de alto nível, não como controlador de física.

Pipeline:

```text
Estado da formiga
    ↓
State Encoder
    ↓
representação textual/estruturada
    ↓
Mini-Transformer
    ↓
decisão abstrata
    ↓
Action Planner
    ↓
ações físicas
```

Exemplo de decisões:

```text
ExploreNorth
FollowFoodTrail
SearchNewArea
ReturnNest
RemainNearFood
```

A LLM não pode executar diretamente:

```text
teleport
ignoreCollision
createFood
modifyEnergy
```

---

# 18. Arquitetura híbrida

O sistema deve permitir:

```text
RuleBased
Neural
Transformer
LLM
Hybrid
```

Uma configuração híbrida possível:

```text
LLM
 ↓
estratégia
 ↓
Neural Network
 ↓
ação
 ↓
Physics
```

A LLM pode ser executada com frequência menor que a rede neural.

Exemplo:

```text
Physics       10 Hz
Neural        10 Hz
LLM            0.5 Hz
```

Os intervalos devem ser configuráveis.

---

# 19. Memória

Cada formiga pode possuir:

```text
ShortTermMemory
LongTermMemory
LastFoodLocation
LastNestLocation
RecentActions
RecentRewards
```

A capacidade de memória é um gene possível.

A memória deve possuir limite para impedir crescimento infinito.

---

# 20. Ambiente 3D

A visualização deve representar:

- terreno;
- ninho;
- fontes de alimento;
- obstáculos;
- formigas;
- trilhas;
- feromônios;
- áreas exploradas.

O 3D é uma **view** do estado da simulação.

Nunca deve ser a fonte oficial do estado.

---

# 21. Renderização eficiente

O sistema deve suportar pelo menos:

```text
500 formigas
```

e ser arquitetado para posteriormente testar:

```text
1.000
5.000
10.000+
```

Usar:

- instancing;
- LOD;
- atualização visual desacoplada;
- batch;
- pooling;
- atualização parcial de entidades.

---

# 22. Telemetria

Este é um subsistema crítico.

Todo experimento deve gerar dados suficientes para reconstrução e análise.

## Eventos

```text
SimulationStarted
SimulationPaused
SimulationFinished

AntBorn
AntDied

FoodDetected
FoodCollected
FoodDelivered

PheromoneDeposited

BrainDecision
RewardReceived

GenerationStarted
GenerationFinished

MutationOccurred

ColonyFoodChanged
PopulationChanged
```

---

# 23. Métricas

A v1.0 deve suportar pelo menos:

### População

1. Population
2. BirthRate
3. DeathRate
4. SurvivalRate
5. AverageAge
6. AgeDistribution

### Alimento

7. FoodCollected
8. FoodDelivered
9. FoodStored
10. FoodConsumption
11. CollectionEfficiency
12. DeliveryEfficiency

### Energia

13. AverageEnergy
14. EnergyConsumption
15. EnergyEfficiency

### Exploração

16. ExploredArea
17. ExplorationRate
18. UniqueLocationsVisited
19. AverageTravelDistance

### Feromônio

20. PheromoneDeposits
21. PheromoneConcentration
22. TrailPersistence
23. TrailEfficiency

### IA

24. DecisionCount
25. DecisionLatency
26. ActionDistribution
27. RewardAverage
28. RewardVariance
29. NeuralInferenceTime
30. LLMInferenceTime

### Evolução

31. Generation
32. MutationCount
33. GeneticDiversity
34. TraitMean
35. TraitVariance
36. TraitDistribution

### Comportamento coletivo

37. GroupSize
38. ColonyCoordination
39. SpecializationIndex
40. BehavioralDiversity

---

# 24. Definições importantes das métricas

Métricas devem ter definição matemática/documental.

Exemplo:

```text
CollectionEfficiency =
FoodDelivered / EnergySpent
```

Se denominador for zero:

```text
resultado = 0
```

Não usar `NaN` silenciosamente.

---

# 25. Dashboard Blazor

O dashboard deve ser desenvolvido separadamente da simulação.

Stack:

```text
ASP.NET Core
Blazor Server
MudBlazor
```

## Tela principal

```text
┌──────────────────────────────────────────────┐
│ Experiment #42                 Tick 928.341  │
├──────────┬──────────┬──────────┬─────────────┤
│ Population│ Food    │ Births   │ Deaths      │
├──────────┴──────────┴──────────┴─────────────┤
│                                              │
│                WORLD VIEW                    │
│                                              │
├───────────────────────┬──────────────────────┤
│ Population            │ Food                 │
│ chart                 │ chart                │
├───────────────────────┼──────────────────────┤
│ Energy                │ IA comparison        │
│ chart                 │ chart                │
└───────────────────────┴──────────────────────┘
```

---

# 26. Visualizações obrigatórias

O dashboard deve possuir:

- população × tempo;
- nascimentos × tempo;
- mortes × tempo;
- alimento armazenado × tempo;
- alimento coletado × tempo;
- energia × tempo;
- área explorada × tempo;
- feromônio × tempo;
- recompensa × tempo;
- diversidade genética × geração;
- características genéticas × geração;
- distribuição de idade;
- distribuição de ações;
- distribuição de cérebros;
- latência de inferência;
- custo computacional por cérebro;
- eficiência da colônia;
- heatmap de movimentação;
- heatmap de feromônio;
- mapa de eventos;
- comparação entre experimentos.

---

# 27. Comparação entre experimentos

O sistema deve permitir selecionar:

```text
Experiment A
Experiment B
Experiment C
```

e comparar:

```text
Population
Food
Energy
Exploration
Survival
Reward
BehavioralDiversity
GeneticDiversity
CPU time
Memory
Inference latency
```

Não gerar uma classificação automática de "melhor IA".

O sistema deve apresentar os dados e permitir interpretação humana.

---

# 28. Reprodução científica

Cada experimento deve possuir:

```text
ExperimentId
Seed
StartDate
Version
ConfigurationHash
CodeVersion
Population
Environment
BrainConfiguration
EvolutionConfiguration
RewardConfiguration
```

O objetivo é poder executar:

```text
Experiment 42
Seed = 123456
```

novamente.

Resultados devem ser comparáveis.

---

# 29. Seeds

Nunca utilizar diretamente:

```csharp
new Random()
```

em componentes independentes.

Criar um serviço:

```csharp
IRandomSource
```

com streams separados:

```text
WorldRandom
GeneticsRandom
BrainRandom
FoodRandom
EventRandom
```

Isso reduz interferência entre subsistemas.

---

# 30. Configuração

Toda regra experimental deve ser configurável.

Exemplo:

```json
{
  "Simulation": {
    "TickDurationMs": 100,
    "InitialPopulation": 500,
    "Seed": 123456
  },
  "Colony": {
    "InitialFood": 1000,
    "NestCapacity": 1000
  },
  "Ant": {
    "LifeExpectancyDays": 80,
    "InitialEnergy": 100
  },
  "Pheromone": {
    "EvaporationRate": 0.01
  }
}
```

A configuração usada deve ser salva junto do experimento.

---

# 31. Persistência

SQLite será o armazenamento inicial.

Entidades:

```text
Experiment
ExperimentConfiguration
SimulationSnapshot
ColonySnapshot
AntSnapshot
MetricSample
SimulationEvent
Generation
GeneticSnapshot
BrainDecision
```

Não salvar todos os dados de todas as formigas em todos os ticks por padrão.

Usar:

```text
event sampling
metric aggregation
snapshots configuráveis
```

para controlar volume.

---

# 32. Estratégia de dados

Separar:

### Dados em tempo real

RAM.

### Dados científicos

SQLite.

### Dados de grande volume

CSV/Parquet futuramente.

### Estado visual

Não persistir como fonte científica.

---

# 33. Snapshot

Um snapshot deve permitir:

```text
salvar
carregar
continuar
inspecionar
```

O snapshot precisa conter:

- tick;
- seed/state do RNG;
- estado das colônias;
- estado das formigas;
- ambiente;
- feromônios;
- estoque de alimentos;
- configuração.

---

# 34. Experimentos da v1.0

## EXP-001 — Baseline

```text
100 formigas
RuleBased
sem evolução
```

Objetivo:

validar mundo, vida, alimento e feromônio.

## EXP-002 — Escala

```text
500 formigas
RuleBased
```

Objetivo:

medir desempenho.

## EXP-003 — Neural

```text
500 formigas
Neural Network
```

Objetivo:

validar inferência e aprendizagem.

## EXP-004 — Híbrido

```text
350 RuleBased
100 Neural
50 LLM
```

Objetivo:

observar interação entre arquiteturas.

## EXP-005 — Evolução

```text
500 formigas
Neural
mutação
seleção
```

Objetivo:

observar mudanças genéticas/comportamentais.

## EXP-006 — Ambiente variável

Alterar:

- posição das fontes;
- quantidade de comida;
- obstáculos;
- distância do ninho.

Objetivo:

testar adaptação.

---

# 35. Regras para interpretação de resultados

A aplicação não deve concluir:

```text
"LLM é melhor."
```

Deve mostrar:

```text
LLM:
FoodDelivered = X
EnergySpent = Y
ExploredArea = Z
```

e permitir comparar os experimentos.

Qualquer conclusão científica deve considerar:

- número de seeds;
- duração;
- configuração;
- população;
- ambiente;
- função de recompensa;
- versão do código.

---

# 36. Testes

## Core

Testar:

- criação de formiga;
- idade;
- energia;
- morte;
- nascimento;
- herança;
- mutação.

## Simulation

Testar:

- movimento;
- colisão;
- alimento;
- feromônio;
- consumo;
- reprodução.

## AI

Testar:

- input;
- output;
- determinismo;
- batch;
- limites.

## Telemetry

Testar:

- eventos;
- métricas;
- agregação;
- persistência.

## Reprodutibilidade

Teste obrigatório:

```text
mesma configuração
+
mesma seed
+
mesma versão
=
mesmo resultado
```

Dentro das tolerâncias numéricas documentadas.

---

# 37. Fases de desenvolvimento

## Fase 0 — Fundação

Criar:

- solução;
- projetos;
- CI/build;
- testes;
- documentação;
- configuração;
- logging.

**Não criar 3D ainda.**

Critério de conclusão:

```text
dotnet build
dotnet test
```

passam.

---

## Fase 1 — Mundo 2D lógico

Implementar:

- World;
- Tick;
- Position;
- FoodSource;
- Nest;
- Ant;
- movimento.

Objetivo:

ter uma simulação funcionando sem gráficos.

---

## Fase 2 — Vida

Implementar:

- idade;
- energia;
- morte;
- nascimento;
- consumo;
- população.

Criar EXP-001.

---

## Fase 3 — Feromônio

Implementar:

- campo;
- depósito;
- detecção;
- evaporação;
- trilhas.

Gerar heatmaps.

---

## Fase 4 — Telemetria

Implementar:

- eventos;
- métricas;
- SQLite;
- snapshots;
- seeds.

Essa fase deve acontecer antes da IA avançada.

---

## Fase 5 — Dashboard

Implementar:

- monitoramento;
- gráficos;
- filtros;
- timeline;
- heatmaps;
- comparação de experimentos.

---

## Fase 6 — IA baseada em regras

Implementar baseline.

O sistema deve conseguir executar 500 agentes.

---

## Fase 7 — Rede neural

Implementar:

- tensor básico;
- rede;
- inferência;
- batch;
- treinamento;
- recompensa.

Primeiro treinar offline.

Depois conectar à simulação.

---

## Fase 8 — Evolução

Implementar:

- genes;
- herança;
- mutação;
- seleção;
- gerações.

Executar experimentos controlados.

---

## Fase 9 — Mini-Transformer

Implementar separadamente:

```text
Tokenizer
Embedding
Attention
FeedForward
TransformerBlock
OutputHead
```

Treinar um modelo pequeno fora da simulação.

Somente depois conectar como cérebro.

---

## Fase 10 — Cérebro híbrido

Implementar:

```text
LLM
 ↓
planejamento
 ↓
NN
 ↓
ação
```

Comparar com:

```text
Rule
NN
LLM
Hybrid
```

---

## Fase 11 — 3D

Somente agora integrar o motor visual.

O 3D deve consumir o estado da simulação.

---

## Fase 12 — Laboratório de experimentos

Criar:

- criação de experimentos;
- execução em batch;
- seeds;
- comparação;
- exportação;
- relatórios.

---

# 38. Performance

O sistema deve medir:

```text
Ticks/sec
CPU %
RAM
GPU %
Inference/sec
Inference latency
Simulation latency
Render FPS
Events/sec
```

A simulação deve conseguir rodar sem renderização.

Exemplo:

```text
Headless mode
```

Isso permite acelerar experimentos.

---

# 39. Modo Headless

Comando conceitual:

```bash
ants simulate \
  --config experiments/exp-005.json \
  --seed 123456 \
  --ticks 1000000 \
  --headless
```

A execução deve produzir:

```text
experiment.db
summary.json
metrics.csv
```

---

# 40. Execução visual

Comando conceitual:

```bash
ants viewer \
  --experiment 42
```

O viewer não deve recalcular a simulação original.

Ele reproduz ou consulta estados salvos.

---

# 41. Versionamento Git

Branches recomendadas:

```text
main
integration/simulation
feature/core
feature/simulation
feature/telemetry
feature/dashboard
feature/neural
feature/evolution
feature/llm
feature/3d
```

Para desenvolvimento paralelo com agentes/IA, cada tarefa deve possuir branch própria.

Fluxo:

```text
feature/*
    ↓
integration/*
    ↓
testes
    ↓
main
```

`main` deve permanecer estável.

---

# 42. Regras para agentes de IA implementadores

Antes de alterar código:

```text
1. Ler docs/
2. Identificar etapa
3. Identificar contratos existentes
4. Verificar testes
5. Implementar
6. Testar
7. Atualizar documentação
```

Uma IA não deve:

- reescrever arquitetura sem autorização;
- criar dependência circular;
- colocar lógica científica no frontend;
- colocar código de renderização no Core;
- substituir interfaces por classes concretas sem justificativa;
- apagar testes para fazer build passar;
- alterar métricas existentes sem atualizar sua definição.

---

# 43. Definition of Done

Uma etapa só é concluída quando:

```text
[ ] Código implementado
[ ] Testes unitários
[ ] Testes de integração quando aplicável
[ ] Documentação atualizada
[ ] Configuração documentada
[ ] Métricas definidas
[ ] Seed reproduzível
[ ] Logs adequados
[ ] dotnet build OK
[ ] dotnet test OK
```

---

# 44. ADRs obrigatórios

Criar:

```text
ADR-001-Arquitetura.md
ADR-002-Determinismo.md
ADR-003-TimeModel.md
ADR-004-Genetics.md
ADR-005-AIBoundaries.md
ADR-006-Telemetry.md
ADR-007-Persistence.md
ADR-008-3DDecoupling.md
ADR-009-LLMIntegration.md
```

Cada ADR deve explicar:

```text
Contexto
Problema
Opções
Decisão
Consequências
```

---

# 45. Critérios de sucesso da v1.0

A versão 1.0 estará funcional quando conseguirmos:

1. criar uma colônia;
2. executar 500 formigas;
3. movimentá-las;
4. detectar comida;
5. coletar comida;
6. retornar ao ninho;
7. armazenar alimento;
8. consumir energia;
9. morrer;
10. nascer;
11. depositar feromônio;
12. seguir trilhas;
13. registrar eventos;
14. gerar métricas;
15. reproduzir uma simulação por seed;
16. comparar experimentos;
17. visualizar gráficos;
18. executar headless;
19. executar uma rede neural;
20. executar pelo menos um cérebro baseado em Transformer;
21. visualizar a evolução genética;
22. visualizar o comportamento coletivo no 3D.

---

# 46. O que NÃO faz parte da v1.0

Não implementar inicialmente:

- visão computacional realista;
- audição;
- reprodução sexual biologicamente detalhada;
- anatomia interna;
- hormônios;
- ecossistema completo;
- predadores complexos;
- clima;
- água simulada fisicamente;
- genética biologicamente real;
- LLM grande;
- treinamento distribuído;
- multiplayer.

Esses itens podem ser considerados em versões futuras.

---

# 47. Roadmap futuro

## v1.1

- múltiplas colônias;
- competição;
- predadores;
- recursos regenerativos.

## v1.2

- sensores mais sofisticados;
- memória episódica;
- especialização.

## v1.3

- Transformer melhor;
- aprendizado contínuo;
- comunicação mais sofisticada.

## v2.0

- ecossistema;
- múltiplas espécies;
- clima;
- reprodução mais realista;
- evolução multiobjetivo.

---

# 48. Princípio final

O sistema não deve ser construído para provar antecipadamente que uma determinada IA é superior.

Ele deve ser construído para **permitir experimentos reproduzíveis**.

A arquitetura deve favorecer:

```text
OBSERVAR
   ↓
MEDIR
   ↓
REPETIR
   ↓
COMPARAR
   ↓
FORMULAR HIPÓTESE
   ↓
TESTAR
```

O objetivo final do Artificial Ant Colony é criar um ambiente onde inteligência individual, aprendizagem, evolução e comportamento coletivo possam ser estudados através de experimentos controlados.

---

# 49. Próximo artefato recomendado

Após esta especificação, o próximo documento deve ser:

```text
docs/ARCHITECTURE-V1.0.md
```

Ele deverá transformar esta especificação em contratos técnicos concretos:

```text
interfaces
classes
enums
DTOs
eventos
dependências
fluxos
diagramas
schemas
```

Somente depois desse documento a implementação da **Fase 0** deve começar.
