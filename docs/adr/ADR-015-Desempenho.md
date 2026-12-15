# ADR 015 — Medir desempenho fora do estado científico

Decisão adotada na consolidação da v1.0.

O relógio da máquina e a carga externa variam a cada execução. O runtime acumula contagens e tempos ao redor de Step. O servidor troca os contadores sob o bloqueio da colônia a cada segundo. A coleta de recursos ocorre fora do bloqueio. A API GET /api/performance devolve 204 até a primeira amostra. Nenhuma medida de desempenho entra no hash do quadro ou na decisão das formigas.

CPU e memória abrangem o processo inteiro. No Windows, o PDH fornece a utilização do motor de GPU mais ocupado do sistema, inclusive por outros aplicativos. Sem suporte ou contadores disponíveis o valor é nulo. Cada aba mede localmente as chamadas de desenho concluídas. Medir a apresentação física dos quadros exigiria instrumentação adicional.

A CLI usa o mesmo medidor em uma janela de duração variável. O teste de escala exclui o banco e o navegador para separar o custo do motor do custo da interface. Veja o [protocolo](../FASE-13.md).
