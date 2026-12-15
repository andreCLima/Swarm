# Fase 3 — Comunicação por feromônios

## O que é medido

O [cenário de demonstração](../experiments/trails.json) usa o esquema 3, que exige Life e Pheromone. As taxas são hipóteses de simulação. O controlador preliminar continua conhecendo a direção do ninho e, nos mapas em grade, mantém a memória de retorno da Fase 2.5.

| Canal | Origem | Interpretação |
|---|---|---|
| FoodTrail, verde | Passo transportando alimento | Indício de trajeto usado por uma coletora |
| NestTrail, violeta | Passo sem carga, inclusive retorno por fome | Tráfego sem carga, sem garantia de direção |
| DangerTrail, vermelho | Morte por qualquer causa | Local de mortalidade, inclusive por idade |

Cada passo com emissão gera um evento PheromoneDeposited com o canal. A emissão por morte também conta. O painel informa depósitos acumulados, quantas exploradoras responderam no último passo e a soma das concentrações selecionadas. A camada Todas soma os três canais, mas colore cada célula pelo mais intenso. A intensidade visual é comprimida para oito bits por canal. A informação científica usada pelo sensor permanece em precisão dupla.

## Modelo numérico

- CellSize admite 10, 20 ou 40 unidades de mundo. A célula pertence ao domínio se o centro for livre. A borda das rochas circulares é aproximada nessa resolução.
- As formigas leem o campo anterior. FoodPerSecond e NestPerSecond são multiplicados pela duração em segundos. DepositCost é o custo adicional por segundo de movimento com emissão. DangerAmount é um pulso sem custo após a morte.
- Depois das decisões, somar os depósitos pendentes. Cada par de células vizinhas ortogonais conectadas troca a diferença de concentração multiplicada por `(1 - (1 - DiffusionRate)^dt) / 4`. Calcular todas as trocas a partir da mesma grade. Bordas, água e obstáculos impedem fluxo.
- Multiplicar cada resultado por `(1 - EvaporationRate)^dt`, com dt em segundos simulados. Os parâmetros são uniformes entre terrenos. O modelo conserva a soma quando a evaporação está desligada, salvo arredondamento.
- Só exploradoras sem alvo visível usam sensores. Três sondas a SensorDistance, nos ângulos 0 e ±SensorAngle em radianos, descartam segmentos obstruídos. Cada uma calcula `FoodTrail / (1 + NestTrail + DangerTrail)`. Acima de Threshold, a diferença lateral orienta o giro, limitado por TurnPerSecond em radianos por segundo. A intensidade central também reduz o giro aleatório. O retorno continua usando a navegação anterior.
- Desligar SensorsEnabled mantém a emissão e o custo. O controle recebe sinal zero. A execução não compartilha memória com as repetições.

## Piloto pareado

Foram executados 2.000 ticks por repetição, população inicial de 100, nas cinco seeds consecutivas de 123456 a 123460. Cada par usa o mesmo mapa e seed. A única intervenção inicial foi a leitura de trilhas. Os comandos estão no [README](../README.md). Troque o nome do arquivo por `forest.json` para o segundo mapa.

| Mapa | Média de entregas sem leitura | Média com leitura | Pares com aumento |
|---|---:|---:|---:|
| Bifurcação | 9,2 | 46,0 | 4 de 5 |
| Floresta | 46,8 | 120,2 | 5 de 5 |

Na Bifurcação, a seed 123457 caiu de cinco para quatro entregas. O piloto mede entregas. Não distingue qual ponte foi escolhida nem demonstra preferência pelo caminho mais curto. A amostra é pequena e o controlador é provisório.

O [CSV de execuções](experiments/phase3.csv) registra mapa, seed, modo, população final, unidades coletadas e entregues e SHA-256 do quadro final. O hash inclui a projeção de calor e os totais. Ele não substitui um snapshot completo do campo e da memória individual, previstos na Fase 4.
