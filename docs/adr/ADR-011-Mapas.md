# ADR-011 — Mapas e navegação da Fase 2.5

## Contexto

O cenário clássico tem obstáculos circulares fixos. A Fase 2.5 requer mapas editáveis e reproduzíveis antes dos feromônios.

## Problema

Como garantir a existência de trajetos sem fornecer às formigas a solução do experimento?

## Opções

Usar a busca global como controlador ou isolá-la na verificação de acessibilidade.

## Decisão

Representar o solo com uma grade imutável e manter posições contínuas. O servidor e a CLI validam cada mapa pelo mesmo código. A* fornece apenas distâncias de referência. No cenário de vida com grade, cada formiga guarda pontos já visitados para o retorno, descarta desvios quando reencontra uma linha de visão livre e limita a lista à quantidade de células da grade. As fundadoras começam dentro da célula do ninho. O cenário clássico preserva seu movimento original.

## Consequências

A validação precede a substituição da execução. Trocar o mapa inicia um novo mundo. O editor não altera o mundo em curso durante o desenho. O processo mantém a memória individual separada do quadro visual. O hash do quadro não inclui essa memória. A Fase 4 deverá incluí-la nos snapshots de retomada. A comparação entre mapas deve registrar os hashes da configuração e do mapa, a versão do motor e a seed dos agentes.
