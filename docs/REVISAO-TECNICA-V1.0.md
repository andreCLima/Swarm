# Revisão técnica do Artificial Ant Colony v1.0

> Revisão inicial. Consulte a [auditoria da implementação](FASE-13.md) para o estado atual.

Esta revisão acompanha a [especificação original](../ArtificialAntColony-Spec-v1.0.md). As referências numéricas apontam para seções dela. As soluções abaixo são propostas para implementação, detalhadas no [desenho da arquitetura](ARCHITECTURE-V1.0.md).

## Parecer

A Fase 0 pode começar com a fundação em C# e .NET 10. O maior risco para o primeiro experimento é a ordem das entregas. A especificação pede o EXP-001 na Fase 2, mas só entrega seu controlador na Fase 6. A solução mais simples é criar o cenário cedo e indicar explicitamente quando o resultado passa a valer como referência.

## Lacunas com impacto nas primeiras fases

| Quando | Evidência | Proposta e forma de verificar |
|---|---|---|
| Fase 0 | A cadeia da §3 pode ser lida como referências entre projetos. A §4 usa nomes diferentes. | Usar os nomes completos da §4. Testar o grafo de referências e rejeitar dependências de interface gráfica no núcleo. |
| Fase 0 | A §37 coloca seeds na Fase 4, mas a §11 já exige mortalidade probabilística. | Validar a seed desde a configuração inicial. Disponibilizar sorteios determinísticos antes da primeira regra probabilística. Persistir o estado na Fase 4. |
| Fase 1 | As §§5–9 deixam em aberto quem recebe o último alimento. | Ler um estado comum, arbitrar intenções e aplicar resultados juntos. Inverter a ordem da coleção de agentes e comparar o vencedor e o estoque. |
| Fase 1 | Ninho e colônia possuem `FoodStore` (§6). | Manter saldo no ninho e expor a soma na colônia. Uma entrega de uma unidade aumenta o total em exatamente uma unidade. |
| Fase 2 | O exemplo de 80 dias (§30) implica 69.120.000 ticks de 100 ms. Em 100.000 ticks passam apenas 2 h 46 min 40 s. | Criar um cenário curto específico para testar envelhecimento. Registrar a escala temporal e manter o perfil científico separado. |
| Fases 3–5 | A §37 pede mapas de calor antes da persistência e do painel. | Validar a matriz de concentrações com testes na Fase 3, persistir amostras na 4 e renderizar na 5. |
| Fase 4 | A §39 permite passar a seed pela CLI e a §30 também a inclui no JSON. | Aplicar o valor explícito da CLI antes de calcular o hash. Exibir a substituição no log e salvar a configuração efetiva. |
| Fase 4 | As §§31–33 limitam o volume de dados e a §40 exige reprodução visual sem recalcular. | Salvar quadros visuais amostrados e marcar lacunas. Reservar snapshots completos para retomada. Testar o visualizador com o motor ausente. |

## Como validar o EXP-001

1. **Fase 2** — Criar a configuração de 100 formigas, sem evolução. Usar sequências de ações prescritas em testes para conferir consumo, entrega, nascimento e morte. Identificar essas execuções como testes de integração.
2. **Fase 3** — Adicionar depósito e detecção. Com difusão e evaporação desligadas, a soma das concentrações deve aumentar pelo total depositado, se não houver saturação.
3. **Fase 4** — Executar o cenário de teste em dois caminhos. Comparar a execução contínua com a retomada de um snapshot intermediário. Conferir estado, eventos científicos e métricas apenas do trecho comum.
4. **Fase 6** — Executar o EXP-001 com o controlador `RuleBased` completo. Guardar configuração, versão, seeds e resultados. Medir escala com 500 agentes no EXP-002, separadamente.

### Primeiro ensaio comparativo sugerido

Pergunta experimental — Qual é o efeito do acesso às trilhas sobre a quantidade de alimento entregue?

Para cada seed, iniciar duas execuções a partir do mesmo mapa e população. Em uma delas, zerar apenas a leitura dos sensores de feromônio. Manter o depósito, seu custo energético, o controlador e a duração iguais. Isso isola o acesso à informação. Registrar a diferença de alimento entregue por par, inclusive quando uma colônia se extinguir. Usar a execução inteira como unidade de análise. As formigas compartilham o ambiente.

Antes da coleta definitiva, fixar a duração, o conjunto de seeds, o tratamento de falhas e a regra de encerramento. Fazer um piloto para verificar se há tempo suficiente para viagens de ida e volta. Publicar resultados individuais e dispersão, sem classificação automática de cérebros.

## Decisões a tomar conforme a fase

| Prazo | Questão a resolver | Critério de aceite |
|---|---|---|
| Antes da Fase 1 | Unidade espacial, limites, colisões e alcance de coleta | Exemplos calculáveis de posição final e distância limite. |
| Antes da Fase 2 | Risco por idade, recuperação de energia, custo de nascimento e destino da carga após morte | Balanço de recursos fecha mesmo quando há morte e nascimento no mesmo tick. |
| Antes da Fase 3 | Tamanho de célula, condições de borda e taxas por tempo simulado | Concentrações finitas e não negativas. Difusão sem perdas conserva a soma dentro da tolerância publicada. |
| Antes da Fase 4 | Dicionário das 40 métricas (§§23–24) e orçamento de armazenamento | Cada métrica publicada indica fórmula, unidade, janela, versão e tratamento de valores ausentes. |
| Antes da Fase 7 | Codificação dos 14 sensores nas entradas da rede e separação de treino e avaliação | Modelo rejeita esquema incompatível. Seeds de avaliação ficam fora do treinamento. |
| Antes da Fase 8 | Seleção de progenitores e definição de geração quando há sobreposição | Reconstruir ascendência e mutações sem confundir pesos aprendidos com genes herdados. |
| Antes das Fases 9–10 | O EXP-004 mistura três populações. A §18 também prevê um único agente híbrido. | Identificar composição populacional e arquitetura individual em campos distintos. Comparar os dois tratamentos em cenários separados. |

O motor 3D, o provedor de inferência e as bibliotecas de treino continuam em aberto. Avaliá-los com cargas representativas quando as interfaces correspondentes estiverem testadas.
