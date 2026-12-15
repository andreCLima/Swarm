# EXP-005 — Evolução

No [monitor](http://127.0.0.1:5180/), escolha um mapa e inicie **Seleção** ou **Sorteio** em **EXP-005**. A confirmação encerra a execução compartilhada e cria uma nova com semente 123456. No [painel](http://127.0.0.1:5180/dashboard), filtre por Bifurcação e selecione execuções com a mesma semente. Compare a diversidade, as mutações e as séries por gene.

A linha do tempo controla o quadro de A. Escolha um ID em Inspeção e consulte a seção Genética para ver os progenitores, as entregas individuais e os dez valores herdados. As distribuições consideram apenas indivíduos vivos no tick selecionado. Geração máxima indica a maior profundidade da linhagem já alcançada.

## Desenho experimental

Ambos os cenários usam os mesmos pesos do EXP-003, 500 fundadoras, 1.600 alimentos no ninho, capacidade de 600, custo de três alimentos por nascimento e intervalo de três segundos. O espaço e o estoque adicionais permitem observar reprodução antes de todas as fundadoras envelhecerem. A comparação válida é entre as duas variantes do EXP-005.

Cada gene começa entre 0,75 e 1,25 e tem 12% de chance de mutação, com deslocamento máximo de 0,05. Somente o tamanho do torneio varia, de um candidato no sorteio para cinco na seleção. Veja o [ADR-008](adr/ADR-008-Evolution.md) para os critérios de desempate, efeitos dos genes e métricas.

## Reproduzir na pasta swarm

```powershell
dotnet build ArtificialAnts.sln -c Release
foreach ($seed in 123456,123457,123458) {
    foreach ($scenario in 'exp-005-control','exp-005') {
        dotnet run -c Release --no-build --project tools/ArtificialAnts.Cli -- simulate "experiments/$scenario.json" --seed $seed --map maps/double-bridge.json --ticks 3600
    }
}
```

## Piloto no mapa Bifurcação

Cada execução simulou seis minutos e registrou 120 nascimentos e 360 coletas. O ninho acumulou as entregas e consumiu parte do estoque para alimentação e reprodução.

| Semente | Progenitores | Entregas | Vivas | Geração máxima | Mutações | Diversidade final |
|---|---|---:|---:|---:|---:|---:|
| 123456 | Sorteio | 313 | 102 | 10 | 129 | 0,13721 |
| 123456 | Seleção | 318 | 102 | 11 | 132 | 0,14200 |
| 123457 | Sorteio | 305 | 104 | 8 | 139 | 0,14185 |
| 123457 | Seleção | 303 | 104 | 8 | 138 | 0,14190 |
| 123458 | Sorteio | 288 | 110 | 8 | 138 | 0,14235 |
| 123458 | Seleção | 284 | 110 | 9 | 138 | 0,14630 |

A seleção terminou com diversidade ligeiramente maior nos três pares. A diferença nas entregas variou de −4 a +5. Três sementes em um só mapa são insuficientes para concluir que o torneio favorece a colônia. Os recursos são finitos e a maior parte das fundadoras envelhece na mesma época.
