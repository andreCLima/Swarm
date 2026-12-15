# Mapas experimentais

## Cenários incluídos

| Arquivo em `maps/` | Desafio |
|---|---|
| baseline.json | Planície aberta com três fontes |
| forest.json | Grama, obstáculos e fontes com diferentes distâncias |
| canyon.json | Corredor irregular de areia e pedra |
| double-bridge.json | Duas travessias de comprimentos diferentes sobre a água |
| maze.json | Passagens alternadas entre paredes |
| scarcity.json | Uma fonte com 35 unidades, além de areia e lama |
| islands.json | Ilhas de grama conectadas por passagens de pedra |

O gerador usa uma seed independente de `Simulation.Seed`. Para repetir o desenho, use a mesma seed do mapa, as mesmas dimensões e a mesma versão do gerador. Guarde o JSON para incluir modificações manuais.

## Editor

Escolha **Ninho** para reposicionar a única colônia. Com **Alimento**, defina a quantidade e clique em uma célula. Repetir na mesma célula substitui a quantidade. A borracha remove fontes e restaura terra. Para alterar uma célula sob o ninho, mova-o primeiro. Desfazer conserva até 40 estados. A câmera aceita os botões de zoom e Shift com a roda do mouse. Arraste com **Mover** no editor ou diretamente na simulação.

## Esquema JSON v1

Cada linha de `rows` ocupa 40 unidades de altura. Cada caractere representa um quadrado de lado 40. A contagem começa em (0, 0) no canto superior esquerdo. A conversão para o mundo contínuo inverte Y e usa o centro da célula. A grade aceita 8–48 colunas e 6–32 linhas. O campo `seed` pode ser nulo. O mapa deve ter um nome e de 1 a 24 fontes com 1 a 999 unidades cada.

A ordem de `rates` segue as cinco primeiras linhas desta tabela.

| Símbolo | Terreno | Velocidade padrão | Custo de movimento padrão |
|---|---|---:|---:|
| . | Terra | 1 | 1 |
| g | Grama | 0,85 | 1,2 |
| s | Areia | 0,7 | 1,5 |
| m | Lama | 0,4 | 2,5 |
| p | Pedra | 0,9 | 1,1 |
| # | Parede | Bloqueado | — |
| ~ | Água | Bloqueado | — |

Os multiplicadores incidem na posição inicial de cada passo. O custo afeta apenas a parcela de movimento por segundo. A validação A* calcula a distância entre centros em quatro direções, sem ponderação energética. A movimentação real admite diagonais, com verificação de todas as células cruzadas. Contato diagonal entre duas células livres separadas por quinas bloqueadas não constitui passagem.

## Interpretação dos ensaios

No EXP-001, seed 123456 e 2.000 ticks, ativar a memória de retorno levou as entregas de 0 a 9 na Bifurcação e de 57 a 49 na Floresta no ambiente local. Uma única repetição não permite generalizar. Uma rota acessível pode não ser descoberta antes da extinção.

Para comparar rotas com rigor, mantenha quantidade de alimento, população e parâmetros iguais. Os modelos incluídos variam em mais de uma característica. Os terrenos ainda não modulam feromônios, previstos para a Fase 3.
