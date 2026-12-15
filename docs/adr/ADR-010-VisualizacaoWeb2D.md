# ADR-010 — Visualização web 2D antecipada

**Status** — Aceita para a Fase 1.

## Contexto

O roteiro original previa o painel na Fase 5. O usuário autorizou antecipar a observação do movimento em 2D.

## Problema

Como manter o ritmo da simulação independente das abas abertas?

## Opções

Executar um mundo por conexão ou manter uma execução compartilhada no servidor com quadros imutáveis.

## Decisão

O projeto ArtificialAnts.Server compõe o motor e a página Blazor Server. Um BackgroundService avança o mundo mesmo sem clientes. A página consulta o último quadro até dez vezes por segundo e o envia via SignalR para um Canvas. Comandos de controle passam pelo coordenador e são serializados entre lotes de ticks. A CLI usa o mesmo motor sem ASP.NET.

## Consequências

As abas compartilham os controles e podem omitir quadros intermediários. A memória do processo mantém o estado até o servidor encerrar. O serviço local não tem autenticação. O painel completo, o armazenamento e a visualização 3D continuam nas fases originais.
