# ADR-009 — Decisões estratégicas do Mini-Transformer

## Status

Aceita na Fase 9.

## Contexto e alternativas

A seção 17 da especificação separa a decisão estratégica da física. Gerar texto livre exigiria interpretar respostas e definir tratamento de falhas. O conjunto de objetivos é pequeno e os sensores já estão estruturados.

## Decisão

Usar um Transformer compacto com uma consulta aprendida que agrega por atenção os sete tokens do estado atual. Os 15 símbolos identificam tanto o sensor quanto sua categoria. A posição na sequência é dispensável. A consulta e os vetores dos sensores têm a mesma largura. Chaves e valores usam diretamente esses vetores. O bloco soma o contexto à consulta e aplica uma transformação densa com tanh e conexão residual. Uma projeção linear classifica cinco objetivos. O desempate favorece o primeiro índice.

O treino offline ajusta todos os pesos por descida de gradiente estocástica com entropia cruzada. A taxa na época e, começando em 1, é 0,05 / (1 + 0,005 × e). Inicialização e embaralhamento usam BrainRandom. A versão 1 fixa a arquitetura, o vocabulário, a grade e o algoritmo. A CLI recebe largura e épocas.

O planejador converte o objetivo em uma intenção por formiga a cada tick. Distância e carga determinam coleta ou aproximação, entrega ou repouso. Juvenis e agentes sem energia repousam. Busca ou trilha inviável resulta em exploração. O motor mantém a autoridade sobre colisões, energia e recursos.

## Consequências

O esquema 6 exige Life, Pheromone, Reward e Transformer. Neural e Evolution ficam ausentes. Os pesos congelados, a versão, a largura, as épocas e a semente de treino participam do hash e do snapshot. A propriedade Transformer nula é omitida para preservar os hashes dos esquemas 1 a 5. A retomada reconstrói o executor sem estado oculto.

O modelo processa um único quadro por vez, sem memória temporal ou geração de texto. A medição LLMInferenceTime ocorre fora do estado determinístico. O controlador híbrido permanece para a Fase 10.
