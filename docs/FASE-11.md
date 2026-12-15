# Fase 11 — Colônia em 3D

Na raiz de swarm, execute `dotnet run --project tools/ArtificialAnts.Server`. No [monitor](http://127.0.0.1:5180/), inicie o experimento desejado e escolha [Vista 3D](http://127.0.0.1:5180/viewer3d.html). O servidor continua simulando quando você muda de página. O monitor 2D segue disponível para navegadores sem WebGL 2.

## Explorar a cena

- Arraste para girar ou inclinar. Use Shift com arraste ou o botão direito para deslocar a câmera.
- A roda e os botões + e − ajustam o zoom. **Topo** alinha a vista ao mapa. **Início** restaura a câmera. Com o foco na cena, use setas, +, − e Home.
- **Congelar vista** suspende a atualização desta aba. Para pausar a simulação compartilhada, use o monitor 2D.
- No [histórico](http://127.0.0.1:5180/history.html), escolha a execução, ajuste a linha do tempo e clique em **Ver em 3D**. O link aponta para o tick efetivamente recuperado, que pode preceder o solicitado. A vista histórica mostra um único quadro.

## Interpretar as camadas

As folhas indicam carga. Fontes menores têm menos alimento e desaparecem quando se esgotam. Em **Todos**, a célula exibe o maior canal da grade, com alimento em verde, ninho em violeta e perigo em vermelho. A opacidade varia com a raiz quadrada da intensidade normalizada.

**Rastros recentes** liga as posições do mesmo ID em até nove quadros recebidos ao vivo. Segmentos maiores que 40 unidades são omitidos. **Área observada** marca em azul células de 20 unidades ocupadas desde a abertura da vista ou troca de execução. A vista pode perder ticks. No histórico, a área cobre apenas as posições do quadro escolhido. Para análise quantitativa, consulte a telemetria científica.

## Exemplo do cenário híbrido

As imagens foram renderizadas fora do navegador com os shaders e as malhas da aplicação, no tick 240 do mapa Clássico, semente 123456. Das 500 formigas, 125 transportavam alimento.

As imagens abaixo registram a Fase 11 antes da correção do eixo vertical. Veja a [vista 3D atualizada](../tools/ArtificialAnts.Server/wwwroot/manual/playwright-3d.png) e o [protocolo de validação](FASE-13.md).

![Formigas transportando alimento ao redor do ninho](phase11-nest.png)

![Vista geral com os três canais de feromônio](phase11-heat.png)

## Verificação

Na raiz da solução, use o SDK .NET e o Node.js 24. Os testes unitários de JavaScript usam o executor integrado. Para os testes de navegador, siga a [instalação do Playwright](../README.md#testes-de-navegador-com-playwright).

```powershell
dotnet build ArtificialAnts.sln -c Release
dotnet test ArtificialAnts.sln -c Release --no-build
node --test tests/*.test.mjs
npm.cmd run test:e2e
```

O teste de renderização usa uma interface WebGL simulada para conferir lotes, atualizações parciais e mudanças de nível de detalhe. O [ADR-013](adr/ADR-013-Visualizacao3D.md) documenta as escolhas do renderizador.
