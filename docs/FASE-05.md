# Fase 5 — Painel científico

Execute `dotnet run --project tools/ArtificialAnts.Server` e abra [Painel científico](http://127.0.0.1:5180/dashboard). O componente Blazor Server em `src/ArtificialAnts.Dashboard` consulta apenas o histórico gravado. Cada aba mantém sua própria seleção.

## Comparar experimentos

1. Filtre pelo mapa. A começa na execução mais recente do filtro. Se houver uma execução com o mesmo mapa, semente e tick inicial, mas sensores em condição oposta, o painel a sugere em B.
2. Escolha A, B e C pelos seletores. Os identificadores abreviados distinguem repetições. Confira a configuração completa no histórico antes de atribuir diferenças aos sensores.
3. Selecione o indicador. As curvas usam ticks absolutos e a legenda mostra somente medições válidas no tick escolhido. Um traço indica ausência de valor, inclusive quando a energia consumida é zero no cálculo de entregas por energia.
4. Arraste a linha do tempo de A para examinar um quadro salvo. Marque **Acompanhar** para voltar ao último quadro. O painel consulta atualizações a cada dois segundos. A seleção de A permanece fixa após reiniciar a simulação.

## Interpretar o mapa

A movimentação conta uma visita por formiga em cada quadro salvo. A área observada é a fração de células visitadas na grade 40 × 24, incluindo obstáculos no denominador. A contagem começa no primeiro quadro da execução, inclusive em retomadas. Compare execuções com intervalos de gravação equivalentes.

Coletas, entregas, mortes e nascimentos usam a posição no primeiro quadro a partir do evento ou, se a formiga estiver ausente, no quadro anterior. Eventos sem posição são omitidos. O vermelho é relativo ao máximo da camada até o quadro escolhido. Os feromônios mostram o campo naquele instante.

Escolha o ID de uma formiga para destacá-la em azul e consultar idade, estágio, energia, posição e carga. O histograma agrupa as formigas vivas por estágio.
