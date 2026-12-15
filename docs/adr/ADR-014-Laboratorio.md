# ADR-014 — Lotes de experimentos registrados no SQLite

## Status

Aceita na Fase 12.

## Contexto

Os controles do monitor compartilham uma colônia. Uma comparação precisa executar as mesmas sementes por cenário e mapa sem substituir essa colônia ou misturar os estados das formigas.

## Decisão

O servidor mantém um lote ativo por vez. Um serviço em segundo plano percorre mapas, sementes e cenários em sequência. Cada combinação cria um motor independente por EngineFactory e usa RecordedRun para armazenar configuração, manifesto, eventos, métricas, snapshots e quadros. O catálogo de oito cenários e oito mapas é carregado no início do serviço. A API aceita apenas chaves desse catálogo e trata sementes como strings decimais para preservar todos os bits.

A tabela adicional ExperimentBatch guarda o plano e os resultados em JSON no mesmo SQLite. A cada início e fim de execução, o serviço atualiza o relatório persistido. O progresso intermediário fica em memória. O cancelamento é verificado entre ticks. Lotes encontrados como ativos em uma nova instância são apresentados como interrompidos. Use um banco por instância do laboratório.

## Consequências

O processamento sequencial limita a concorrência de gravação e permite inspecionar cada execução com os recursos existentes. O custo de armazenamento cresce com o número de ticks e de combinações. Os limites de 100 execuções e 100.000 ticks por execução contêm esse custo. O servidor recusa um segundo lote simultâneo. O encerramento inesperado pode deixar a execução em curso fora do resumo. O laboratório não retoma lotes automaticamente. A configuração do motor e os formatos de snapshot permanecem inalterados.
