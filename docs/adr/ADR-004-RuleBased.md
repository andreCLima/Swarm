# ADR-004 — Controle determinístico por regras

## Estado

Aceita na Fase 6.

## Decisão

O Core define `IBrain`, `SensorFrame`, `Intent` e `RuleBasedBrain`. A política não recebe o mundo nem altera o estado. Usamos uma estrutura tipada em vez de um vetor genérico nesta fase para evitar alocações por agente e preservar a precisão dos limiares. A política não sorteia valores. A exploração mantém o fluxo WorldRandom original e as disputas continuam em FoodRandom.

O motor consulta o quadro anterior. A idade é representada pelo estágio. Energia varia de zero a MaxEnergy. Carga, alcance do ninho com passagem livre e presença de estoque são booleanos. Preservamos o conhecimento do estoque usado pela simulação anterior. A distância à fonte visível mais próxima varia de zero a DetectionRange em unidades do mundo. Fonte ausente tem ID e distância nulos. A busca é linear no número de fontes e testa a passagem livre.

Na ausência de alvo, três sondas locais medem alimento dividido por um mais ninho mais perigo. O resultado é não negativo, com zero em passagem bloqueada e leitura ausente quando desativada. Cada sonda consulta três canais e testa a passagem. A política compara o maior sinal com Threshold. A direção exata, o contorno de obstáculos, os depósitos, a memória de retorno, os custos e a disputa por recursos permanecem no motor.

## Consequências

Cada agente do início do passo produz uma intenção. A ordem é repouso obrigatório, transporte, alimentação com estoque, fonte visível, trilha forte e exploração. Um nascimento só decide no próximo passo. A telemetria conta intenções por ação nos ticks de medição. As recusas por esgotamento geram PickupRejected. Quadros e snapshots guardam as decisões individuais em Decisions. Quadros antigos continuam legíveis, sem decisões retroativas.

O manifesto identifica RuleBased-v1. Os hashes das configurações existentes não mudam. A serialização de novos quadros com vida inclui as decisões e altera o digest do quadro. Para comparar a física com versões anteriores, exclua apenas Decisions e os novos eventos PickupRejected.
