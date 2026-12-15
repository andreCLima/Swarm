# ADR-003 — Tempo simulado

**Status** — Aceita para configuração na Fase 0 e aplicação na Fase 1.

## Contexto

Simulações devem poder rodar em velocidades diferentes com a mesma sequência de estados.

## Problema

Como calcular o tempo sem depender da velocidade de renderização?

## Opções

Usar tempo de relógio entre atualizações ou duração fixa por passo.

## Decisão

Exigir `TickDurationMs` inteiro positivo na configuração. O estado inicial corresponde ao tick zero. Na Fase 1, calcular o tempo em milissegundos pelo produto verificado em 64 bits do número de ticks concluídos pela duração.

## Consequências

Com 100 ms por tick, dez passos representam um segundo simulado. Pausar preserva o contador. Acelerar muda apenas a frequência de chamadas. O teste atual valida o parâmetro. Testes de avanço e estouro entram com o relógio do motor.
