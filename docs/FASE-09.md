# Fase 9 — Mini-Transformer

Inicie o servidor com `dotnet run --project tools/ArtificialAnts.Server` na raiz de swarm. No [monitor](http://127.0.0.1:5180/), selecione **Mini-Transformer · 500**. A confirmação encerra a execução compartilhada e inicia outra no mapa selecionado. O [painel](http://127.0.0.1:5180/dashboard) identifica o modelo e permite comparar as execuções.

## Treino e reprodução

O cenário [transformer.json](../experiments/transformer.json) já inclui os pesos. Para reproduzi-lo no PowerShell, use um arquivo de saída novo. A CLI recusa sobrescrever modelos existentes.

```powershell
dotnet build ArtificialAnts.sln -c Release
dotnet test ArtificialAnts.sln -c Release --no-build
dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- train-transformer experiments/exp-002.json transformer-local.json 16 200
dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- simulate transformer-local.json --map maps/double-bridge.json --ticks 1200 --db phase9.db
dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- simulate experiments/exp-002.json --map maps/double-bridge.json --ticks 1200 --db phase9.db
```

A largura aceita valores de 4 a 64 e o número de épocas de 1 a 500. O treino exige ciclo de vida e sensores de trilha ativos. A semente de treino vem do cenário de origem. Usar `--seed` na simulação altera apenas a semente da execução. Para visualizar os resultados da CLI no painel padrão, omita `--db phase9.db` nos dois comandos.

## O que foi aprendido

O modelo usa estágio, energia, carga, presença no ninho, estoque, fonte visível e trilha forte. Os objetivos são repousar, voltar ao ninho, buscar alimento, seguir trilha e explorar. O [ADR-009](adr/ADR-009-LLMIntegration.md) detalha o planejador e o esquema 6.

O treino usa exemplos sintéticos da Fase 7 com rótulos derivados das regras. Após remover duplicatas por sequência de tokens, a primeira combinação de cada grupo de cinco por objetivo fica reservada para validação. Foram 48 combinações para treino e 16 para validação.

A CLI exige redução da entropia cruzada média e pelo menos 95% de concordância entre o objetivo previsto e o rótulo. O primeiro ensaio acertou 15 de 16. Após classificar a alimentação no ninho como objetivo de retorno já alcançado, o modelo de largura 16 treinado por 200 épocas com semente 123456 acertou 16 de 16. A perda média caiu de 1,53979 para 0,00763. A validação orientou esse ajuste, portanto não é uma avaliação independente de generalização.

Hash da configuração publicada em SHA-256 `3C986D8AC3B087D6A9916F04A37736CBE722282799D9EEA2C97346F35F594AE5`.

## Piloto no mapa Bifurcação

Em 1.200 ticks de 100 ms, cada controlador tomou 600.000 decisões com 500 formigas e semente 123456. Tanto o Mini-Transformer quanto o EXP-002 registraram 200 coletas, 26 entregas, 326 alimentos no ninho e 500 sobreviventes. Ambos terminaram com o mesmo hash de quadro, também reproduzido ao retomar o Mini-Transformer no tick 600.

`D3AE0DD9310CD8558FCCCAFB3CFB0F35CDF121CF97093494CBCC719ED80C83CF`

A métrica `LLMInferenceTime` mede em milissegundos o tempo de processamento do lote de formigas no tick amostrado, incluindo a preparação dos tokens e o planejamento. O piloto verifica imitação e repetibilidade em um mapa e uma semente. Não demonstra vantagem sobre as regras.
