# Fase 12 — Laboratório de experimentos

Execute `dotnet run --project tools/ArtificialAnts.Server` na raiz de swarm e escolha **Experimentos** no monitor. Para manter um histórico independente em uma segunda instância, use o PowerShell.

```powershell
dotnet run --project tools/ArtificialAnts.Server -- --urls http://127.0.0.1:5181 --database ../../artifacts/laboratorio.db
```

Abra o [laboratório da segunda instância](http://127.0.0.1:5181/lab.html). Cada servidor lê apenas o seu banco. A simulação do monitor continua enquanto o laboratório executa o lote.

![Tela do laboratório com comparação por mapa e resultados individuais](phase12-lab.png)

## Criar e acompanhar

1. Informe um nome e a duração de cada execução, de 1 a 100.000 ticks. Os cenários disponíveis usam 100 ms por tick.
2. Separe as sementes por vírgula, espaço ou ponto e vírgula. Use inteiros distintos de 0 a 18446744073709551615.
3. Marque cenários e mapas. Cada combinação roda uma vez por semente, até 100 execuções por lote. Escolher vários mapas permite estudar o ambiente variável do EXP-006 com fontes, terreno e obstáculos diferentes entre as execuções.
4. Clique em **Iniciar lote**. A página pode ser fechada enquanto o servidor permanece ativo. **Cancelar lote** mantém as execuções concluídas e salva o último estado da execução interrompida.
5. Em **Lotes salvos**, escolha um relatório. **Usar este plano** copia os parâmetros para uma nova execução com os arquivos instalados atualmente. Compare os hashes para identificar alterações.

## Ler os resultados

As barras mostram médias aritméticas por cenário e mapa para as sementes concluídas. Passe o ponteiro sobre uma barra de entregas para consultar o mínimo e o máximo. A tabela tem rolagem horizontal. **Ver em 3D** abre o estado final de uma execução.

- Coletas e entregas são acumuladas. Estoque e população viva são valores finais. Sobrevivência é a porcentagem das fundadoras ainda vivas.
- Energia gasta soma os débitos individuais. Área observada é a porcentagem de células visitadas em uma grade de 40 por 24, considerando o início, cada 20 ticks e o fim.
- Recompensa média e diversidade genética usam a última medição. Um traço indica ausência da métrica.
- O tempo em segundos inclui a simulação e a gravação durante o laço. A inferência em milissegundos é a média por lote de decisões em todos os ticks de cada execução com modelo. Carga do computador e concorrência com o monitor afetam os tempos.

Exporte **CSV** para análises por execução, **JSON** para registrar o plano, os resultados, as médias e os hashes ou **Relatório Markdown** para compartilhar uma síntese. O JSON registra os identificadores dos cenários. Os pesos e os mapas completos ficam nos arquivos do projeto e nos snapshots do banco. Compare condições iniciais e sementes equivalentes.

## Piloto

Use EXP-002 e Híbrido, os mapas Bifurcação e Floresta, as sementes 123456, 123457 e 123458 e 1.200 ticks. Cada execução começou com 500 formigas e estoque de 800 unidades. Os resultados abaixo somam as três sementes por mapa.

| Mapa | Regras · entregas | Híbrido · entregas |
|---|---:|---:|
| Bifurcação | 88 | 110 |
| Floresta | 362 | 362 |

O híbrido entregou mais na Bifurcação. Na Floresta houve empate em cada semente. O resultado da Bifurcação não se repetiu no segundo mapa. Os seis hashes da Bifurcação coincidiram com os do [piloto anterior](experiments/phase10.csv).

Consulte o [relatório](experiments/phase12.md), o [CSV](experiments/phase12.csv), o [JSON](experiments/phase12.json) e a [decisão de arquitetura](adr/ADR-014-Laboratorio.md).
