# ADR-013 — Visualização 3D por instâncias

## Status

Aceita na Fase 11.

Na consolidação, a malha passa a converter as linhas do mapa, numeradas a partir do norte, para as coordenadas do motor, onde Y cresce para o norte. A câmera projeta o norte no topo da vista superior. O teste `orientation.spec.cjs` usa terreno assimétrico para detectar inversões.

## Contexto

O monitor e o histórico já fornecem quadros completos. A seção 21 pede suporte a 500 agentes, redução de detalhes à distância e atualização visual independente do tempo científico.

## Decisão

Usar WebGL 2 no servidor web existente. O navegador solicita GET /api/frame e agenda a próxima consulta 100 ms após o término da anterior. No histórico consulta GET /api/runs/{id}/frame/{tick} uma vez. Não há comandos de alteração da simulação na página. A câmera ortográfica projeta X e Y do mundo e acrescenta altura visual.

O terreno é criado por execução. Cada modelo de formiga compartilha a própria malha. A partir de 1,65 pixels CSS por unidade, o lote passa a usar antenas e pernas articuladas. Geometria de transporte, fontes, rastros e terreno usam lotes próprios. Os buffers crescem em potências de dois e são reutilizados. Apenas o intervalo entre o primeiro e o último valor alterado é reenviado. A textura do campo é atualizada integralmente. A câmera é redesenhada com requestAnimationFrame, sem avançar o relógio.

## Consequências

A implementação funciona sem serviço externo ou instalação de outro motor. O tráfego de rede ainda inclui todo o quadro. A altura das rochas, o movimento das pernas e o tamanho do ninho têm finalidade visual. A memória de rastros é limitada a nove amostras e reiniciada na troca de execução. Uma nova medição em hardware real será necessária para avaliar taxas de quadros com populações maiores.
