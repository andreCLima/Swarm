# ADR-001 — Limites da solução

**Status** — Aceita para a Fase 0.

## Contexto

Experimentos precisam rodar sem interface gráfica.

## Problema

Como impedir que configuração e validação dependam do ambiente de execução?

## Opções

Concentrar as regras na CLI ou isolá-las em uma biblioteca de domínio.

## Decisão

Usar Core para tipos e validação, CLI para arquivos e logging e xUnit para verificar os contratos. Criar os demais projetos conforme o [grafo da arquitetura](../ARCHITECTURE-V1.0.md) nas respectivas fases.

## Consequências

O Core depende apenas das bibliotecas padrão. O teste de referências verifica o projeto e o assembly. A CLI pode evoluir sem alterar as regras do experimento.
