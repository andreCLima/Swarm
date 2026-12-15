# ADR-007 — Persistência e retomada

## Contexto

Uma mesma seed identifica diferentes configurações e mapas. O quadro público omite o trajeto lembrado e reduz a precisão do mapa de calor.

## Problema

Inspecionar e retomar o experimento em um tick salvo sem perder a origem.

## Opções

Recalcular desde o início ou manter registros por tick e snapshots completos periódicos.

## Decisão

Adotar SQLite em modo WAL. Salvar os registros e o progresso do tick em uma transação. ExperimentRun incorpora configuração efetiva, seed sem perda de precisão, hashes, manifesto, estado e vínculo com a execução de origem. SimulationEvent, MetricSample e BridgeCrossing registram observações. VisualFrame guarda quadros amostrados. SimulationSnapshot armazena JSON compactado em gzip e SHA-256.

O snapshot v1 inclui movimento, mundo, saldos, idade, energia, memória por ID, concentrações em precisão dupla, configuração e acumuladores. O próximo ID deriva da população inicial e dos nascimentos. O gerador por contador usa a seed, o tick e chaves estáveis. Ordenar os IDs das memórias antes da serialização.

## Consequências

Retomar sempre cria outro ID. Conferir integridade, versão do formato, gerador, identidade do mapa e da configuração antes da restauração. A compatibilidade numérica entre versões diferentes do motor não é garantida. A troca de versão do estado exige revisão do formato. Uma falha de gravação interrompe o avanço e tenta marcar a execução incompleta sem deslocar o último tick confirmado.
