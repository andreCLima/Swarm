# ADR-012 — Planejamento periódico e execução neural

## Status

Aceita na Fase 10.

## Contexto

A seção 18 prevê decisões em frequências diferentes. Cada modelo publicado na Fase 7 e na Fase 9 foi treinado por imitação. Queremos avaliar a composição mantendo os mesmos pesos dos controles. O EXP-004 especifica também uma população com arquiteturas distintas.

## Decisão

O esquema 7 exige Hybrid e os dois modelos congelados. Com planejamento a cada 20 ticks de 100 ms, a estratégia é atualizada a 0,5 Hz e o executor opera a 10 Hz. Cada formiga planeja ao decidir pela primeira vez e quando a idade do plano alcança PlanningIntervalTicks. O valor deve ser inteiro positivo. O período da rede é o próprio TickDurationMs.

O plano registra o tick dos sensores e uma das cinco preferências de ação. Um objetivo de busca favorece aproximação ou coleta segundo o alcance. O retorno favorece entrega ou repouso ao chegar ao ninho. A cada passo, o executor soma PlanBias, um valor positivo finito, à pontuação da ação preferida antes da seleção pela rede. Ele aplica a mesma máscara de ações permitidas da Fase 7. A preferência pode perder para outra pontuação. Isso permite reagir a mudanças entre planejamentos sem treinar uma nova rede condicionada ao objetivo.

As decisões do quadro anterior fornecem os planos pelo ID, inclusive após retomada. Um recém-nascido ainda sem decisão recebe um plano na primeira consulta. O tick do plano usa o quadro de entrada. A decisão correspondente aparece no quadro seguinte. A restauração rejeita planos ausentes, expirados ou inválidos.

O esquema 8 exige Mix e os mesmos dois modelos. A soma dos três grupos positivos deve ser a população inicial. O controlador é definido por faixas contíguas de IDs em ordem de regras, neural e Transformer. Os IDs posteriores repetem o ciclo. Mortes não provocam redistribuição. Cada intenção registra o controlador usado.

## Consequências

As novas propriedades opcionais são omitidas quando nulas, preservando os formatos dos cenários anteriores. Os planos e identificadores de controlador entram no hash do quadro quando presentes. Por isso, a comparação entre controladores considera as métricas físicas. O hash permite verificar a repetição da mesma execução. O registro de tempo por lote permanece fora do estado determinístico.

O bônus e o intervalo podem causar persistência em um objetivo desatualizado. Novos experimentos devem variar esses fatores e o mapa para estimar sua influência.
