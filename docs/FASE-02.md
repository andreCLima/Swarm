# Fase 2 — Ciclo de vida e recursos

O [cenário preliminar](../experiments/exp-001.json) começa com 100 adultas, 160 unidades de alimento no ninho, 360 nas fontes e capacidade de 140 indivíduos. A simulação usa uma política provisória de exploração e retorno. O agente conhece a direção do ninho e procura a fonte visível mais próxima. Evita obstáculos com desvios locais. A posição do ninho é conhecida sem aprendizado.

## Parâmetros da seção Life

| Campos | Interpretação |
|---|---|
| JuvenileMs, AdultMs, AgedMs | Fim da fase juvenil, início da idade adulta e início da velhice em milissegundos de idade. As fundadoras começam em AdultMs. |
| BasalCost, MoveCost, CarryCost | Energia por segundo simulado de metabolismo, movimento realizado e transporte iniciado com carga. |
| MaxEnergy, FeedBelow, MealEnergy | Energia inicial e máxima, limite inclusivo para procurar refeição e energia recuperada por unidade consumida. |
| DetectionRange, PickupRange, NestRange | Raios de visão, coleta e interação com o ninho em unidades do mapa. |
| AgingRiskPerSecond, StarvationRiskPerSecond | Probabilidades por segundo na velhice e com energia zero. Para cada risco, a sobrevivência em t segundos é (1 − p) elevado a t. Os dois fatores se multiplicam. |
| BirthCost, BirthIntervalMs | Unidades gastas por nascimento e intervalo entre oportunidades. Há no máximo um nascimento por tick. |

## Ordem de atualização

1. As formigas vivas com energia, exceto juvenis, leem o mesmo mapa. Cada uma carrega no máximo uma unidade. A fila por fonte usa o sorteio FoodRandom com finalidade 1, depois o ID. Recusas custam metabolismo basal.
2. Registrar entregas, coletas, idade, estágio e custos. Aplicar risco de morte. A carga de quem morre é registrada como perda.
3. Alimentar sobreviventes no ninho por energia crescente, com desempate por ID. Cada refeição consome uma unidade. Indivíduos sem energia fora do ninho ficam imóveis e sujeitos ao risco de morte.
4. Se houver pelo menos um adulto com energia, vaga e recursos, admitir um juvenil na oportunidade de nascimento. Ele começa com idade zero e energia máxima. Seu ID nunca é reutilizado.
5. Publicar o quadro e os eventos do tick. A API expõe somente o último quadro. Os acumulados do painel sobrevivem a pausas e são zerados ao reiniciar.

## Verificação

- População atual = população inicial + nascimentos − mortes.
- Coletas = entregas + cargas em transporte + perdas.
- Alimento inicial = fontes restantes + cargas + estoque + consumo + perdas. O consumo inclui reprodução.
- Energia média = média das energias dos indivíduos vivos dividida por MaxEnergy, em porcentagem. A interface mostra zero quando não há sobreviventes.

Não há regeneração de fontes, mutação ou feromônio neste cenário. O tempo acelerado permite observar mudanças em minutos. Os parâmetros não representam medições de uma espécie real.
