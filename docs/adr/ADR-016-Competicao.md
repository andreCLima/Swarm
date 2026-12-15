# ADR 016 — Dois ninhos em uma arena independente

Decisão da v1.1, fases 14 a 20.

O modo individual representa uma colônia por quadro. Para manter seus arquivos, seus hashes e o histórico compatíveis, a arena coordena dois motores. Cada um tem ninho, população, estoque, cérebro, memória de rotas, reprodução e grade de feromônios próprios. A identidade de uma formiga é o par lado e número. A arena compartilha o relógio e as fontes.

Cada passo tem três etapas. Os dois motores leem as fontes no início do passo e produzem pedidos de coleta. Para cada fonte, a simulação ordena os pedidos pela chave pseudoaleatória da formiga e concede até o limite disponível. Os dois lados recebem o mesmo saldo antes de concluir o ciclo de vida. O modo individual usa as mesmas etapas com uma lista de pedidos.

A clareira mede 19 por 11 células. Os ninhos estão à mesma distância das três fontes centrais. A esquerda recebe a semente escolhida, a direita recebe a semente seguinte. A volta troca as estratégias e conserva o sorteio de cada posição. Para estudar o efeito do acaso, repita o confronto com outras sementes.

A opção de evitar rivais consulta as células ocupadas no início do passo. Durante a exploração livre, se a célula a meia largura de distância adiante for outra célula e tiver rivais, a formiga inverte a direção. Coleta, retorno e sinais de trilha continuam prioritários. Não há colisão física ou transferência entre estoques.

O serviço da arena controla uma competição por servidor. Inicia pausado, usa um identificador por competição e rejeita comandos de outra partida. Os resultados ficam em memória. O arquivo JSON registra o plano, as partidas concluídas e a classificação. Não permite retomar o estado intermediário. Os registros científicos da simulação individual continuam no SQLite.

As versões 2D e 3D consomem o mesmo quadro. No WebGL o segundo grupo usa identificadores negativos apenas para a animação e uma cor por instância. Os controles de exibição são locais à aba.
