# ADR-006 — Registro de métricas e travessias

## Contexto

A visualização pode pular quadros. O custo de uma travessia depende de cada passo e das refeições.

## Problema

Medir deslocamentos e energia sem modificar as decisões das formigas ou depender da taxa de atualização do navegador.

## Opções

Reconstruir as viagens por quadros visuais ou consumir a transição completa do motor em cada tick.

## Decisão

O motor fornece débitos de energia por ID. Observation, em ArtificialAnts.Telemetry, processa quadros consecutivos e débitos antes da amostragem. ArtificialAnts.Runtime coordena o motor, a observação e a gravação para ambos os hosts. A telemetria e o armazenamento dependem apenas dos contratos do Core e de suas bibliotecas de infraestrutura.

## Consequências

O custo inclui a energia efetivamente debitada, mesmo em um tick com recuperação. A memória das passagens incompletas entra nos snapshots. A geometria reconhecida, as janelas e as métricas estão descritas no [guia da Fase 4](../FASE-04.md).
