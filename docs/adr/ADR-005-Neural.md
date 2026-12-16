# ADR-005 — Rede neural treinada offline

Aceita na Fase 7.

## Treinamento e dependências

O Core define IBatchBrain, o modelo e as recompensas. ArtificialAnts.AI implementa inferência. ArtificialAnts.Training treina fora da simulação. A CLI chama o treinador. O Runtime injeta a política na criação e na retomada. O motor continua responsável por sensores, conflitos, custos e restrições físicas.

O modelo v1 recebe 14 entradas do SensorFrame. Usa duas camadas densas de mesma largura configurável com ReLU e sete logits na ordem de ActionKind. Cada neurônio guarda viés e pesos de entrada. EXP-003 usa largura 24. A escolha mantém as informações disponíveis na Fase 6 e evita completar um vetor maior com dados artificiais.

## Entradas

Cada transformação tem custo constante após a leitura dos sensores. As entradas são adimensionais no intervalo de zero a um.

| Índice | Transformação |
|---|---|
| 0–3 | Juvenil, energia esgotada, energia dividida pelo máximo, energia abaixo ou igual ao limite de alimentação |
| 4–6 | Carga, ninho alcançável dentro do raio, estoque disponível |
| 7–9 | Fonte presente, distância dividida pelo alcance de detecção, fonte ao alcance da coleta |
| 10–13 | Sinais esquerdo, central e direito divididos por um mais o próprio sinal, máximo acima do limiar |

A ausência de fonte zera os três campos de alimento. Sondas desativadas ou ausentes produzem zeros. A rede recebe um lote por tick. O executor seleciona a maior pontuação entre ações permitidas, desempata pela ordem do enum e conserva o ID de cada agente. O motor valida a cardinalidade, os IDs e os alvos antes de efetivar os pedidos.

## Aprendizagem

A política da Fase 6 rotula combinações sintéticas de estágio, energia, posição relativa ao ninho, estoque, carga, distância e sinais. A grade de treino usa fração 0,35 dos intervalos e a de validação usa 0,63. A validação exclui casos repetidos de energia zero. O treino usa entropia cruzada, retropropagação, SGD com passo 0,08 e lotes de até 32. Inicialização e permutações usam BrainRandom com a semente do cenário. A exportação exige queda na perda e concordância bruta de pelo menos 95% antes da máscara de ações.

O esquema 4 inclui pesos, versão, largura, semente de treino, épocas e coeficientes de recompensa. O hash do cenário inclui o modelo. Snapshots guardam o cenário completo. Os esquemas anteriores continuam válidos. A medição do tempo de inferência usa o relógio apenas no Runtime e fica fora do estado determinístico.

### Tolerância entre sistemas

No mesmo ambiente, o treino se repete bit a bit. Os pesos de referência do EXP-003 foram gerados no Windows. Em outro sistema, `MathF.Exp` usa a biblioteca matemática local e pode diferir no último bit. No Linux, a diferença observada fica perto de 1e-7. A comparação com os pesos gravados aceita diferença absoluta de até 1e-4 por peso. A repetição no mesmo ambiente continua exata.

## Recompensa observada

Cada agente presente no início do passo recebe +10 por coleta efetiva, +20 por entrega, −10 por morte e −0,1 por unidade de energia debitada. Os coeficientes constam no manifesto e podem ser ajustados em Reward no esquema 4. Uma disputa perdida não gera prêmio. O campo Done indica morte. Os quadros salvos guardam intenções e recompensas individuais. As métricas registram média e variância populacional do tick.

Os pesos permanecem congelados durante a execução. O treino usa imitação supervisionada. As recompensas servem para avaliação, sem atualização por reforço.
