# ADR-008 — Evolução com gerações sobrepostas

Aceita na Fase 8.

## Escopo

O esquema 5 acrescenta Evolution ao cenário neural da Fase 7. Os esquemas 1 a 4 preservam o ciclo de vida original. O modelo treinado continua congelado. As diferenças hereditárias estão nos dados de cada agente, com sorteios exclusivos do fluxo GeneticsRandom. A configuração determina a ordem dos dez genes, seus limites e as probabilidades de mutação. O perfil guarda os valores na mesma ordem.

## Progenitores e herança

O ninho continua limitando nascimentos por estoque, intervalo e capacidade. O EXP-005 exige dois adultos distintos vivos com energia positiva. O primeiro torneio sorteia até cinco candidatos sem reposição. Vence quem acumulou mais entregas, com desempate por energia e depois pela ordem sorteada. O segundo torneio exclui o vencedor anterior. O controle usa tamanho um, equivalente a sorteio uniforme. A pontuação acumulada pode favorecer adultos mais velhos.

Cada gene tem probabilidade igual de vir de cada progenitor. Uma mutação soma um deslocamento uniforme de até MutationStep vezes a amplitude do gene em cada direção. O valor final respeita os limites. O contador inclui apenas valores que mudaram. Os pesos da rede não sofrem mutação.

G0 identifica as fundadoras. A geração de um descendente é um mais a maior geração dos dois progenitores. As gerações coexistem. GenerationStarted registra a primeira ocorrência de uma profundidade e GenerationFinished marca profundidades ultrapassadas pela menor geração viva, sem possibilidade de reaparecer. O fim da execução não implica o desaparecimento da última geração.

## Efeitos dos fatores

| Gene | Efeito no simulador |
|---|---|
| Exploration | Multiplica a curva aleatória durante a exploração |
| FoodPreference | Modula o alcance de busca de alimento entre os raios de coleta e detecção |
| PheromoneSensitivity | Multiplica a leitura do sinal de alimento |
| Speed | Multiplica o deslocamento e o custo de movimento |
| EnergyEfficiency | Divide o custo de movimento |
| MemoryCapacity | Multiplica a raiz quadrada do número de células para limitar as curvas lembradas |
| RiskTolerance | Divide o peso do sinal de perigo |
| Sociality | Multiplica a quantidade depositada e o custo do depósito |
| Persistence | Modula quanto um sinal forte reduz a curva aleatória |
| SensorRange | Multiplica a distância das sondas de trilha |

## Observação e persistência

O manifesto diferencia Selection-v1 e RandomParents-v1. A tabela ExperimentRun guarda a configuração completa. GeneticInheritance registra o perfil no nascimento. VisualFrame e SimulationSnapshot guardam o perfil de cada indivíduo vivo, suas entregas e o estado acumulado. Uma retomada conserva as linhagens e a contagem de mutações.

Generation é a maior profundidade já alcançada. MutationCount é acumulado. GeneticDiversity é a média dos dez desvios padrão populacionais dos fatores dos indivíduos vivos. TraitMean e TraitVariance têm uma série por característica. A distribuição por geração é calculada sobre os indivíduos vivos do quadro selecionado. Uma população vazia não produz média, variância ou diversidade.
