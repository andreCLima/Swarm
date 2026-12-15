# ADR-002 — Identidade da configuração

**Status** — Aceita para a Fase 0.

## Contexto

A mesma configuração pode ser escrita com diferentes espaços e ordens de propriedades.

## Problema

Como identificar os parâmetros usados após uma substituição de seed?

## Opções

Calcular o hash do arquivo original ou dos valores efetivos normalizados.

## Decisão

Exigir seed explícita no arquivo válido e aplicar a substituição da CLI em memória. Serializar os campos inteiros da versão 1 em ordem ordinal recursiva, sem espaços extras. Calcular SHA-256 sobre os bytes UTF-8 sem BOM.

## Consequências

A ordem das propriedades de entrada deixa de afetar o resultado. Preservar o vetor de teste do exemplo. A identificação completa de uma execução também exigirá as versões do código, do mapa e dos modelos. O gerador de sorteios será validado antes do primeiro uso probabilístico.
