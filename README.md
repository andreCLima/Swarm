<div align="center">

# 🐜 Swarm

**Um laboratório de vida artificial para observar como mil formigas encontram comida, formam trilhas e disputam recursos.**

[![CI](https://github.com/andreCLima/Swarm/actions/workflows/ci.yml/badge.svg)](https://github.com/andreCLima/Swarm/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![C#](https://img.shields.io/badge/C%23-239120)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-09694b)](https://github.com/andreCLima/Swarm/blob/main/LICENSE)
![WebGL 2](https://img.shields.io/badge/WebGL-2-990000)

[Começar](#como-rodar) · [Primeira disputa](#primeira-disputa) · [Manual em PDF](tools/ArtificialAnts.Server/wwwroot/manual/Swarm-v1.pdf) · [Guia técnico](GUIA-TECNICO.md)

<img src="docs/demo-arena.gif" width="600" alt="Animação da arena em 3D. Formigas vermelhas e azuis saem dos ninhos, atravessam as passagens entre as rochas e formam trilhas até o alimento no centro. O placar sobe até o fim da segunda partida, quando as estratégias trocam de lado e o resultado fica 198 a 161.">

*Mapa Passagens · Regras × Híbrido com troca de lados · semente 123456 · 500 formigas de cada lado · vídeo acelerado*

</div>

## Quem encontra o melhor caminho?

Na primeira partida, as formigas que seguiam regras entregaram **198** unidades de comida. As que usavam inteligência híbrida entregaram **161**. Parecia uma vitória clara. Então as estratégias trocaram de lado.

| Estratégia | Ida | Volta | Total |
| --- | ---: | ---: | ---: |
| Regras | 198 | 161 | **359** |
| Híbrido | 161 | 198 | **359** |

O lado esquerdo venceu as duas partidas. As estratégias empataram. Esse é um dos experimentos que você pode repetir no Swarm. Troque a semente, abra outro mapa ou mude o tempo de jogo para descobrir se o resultado se mantém.

## Como rodar

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) e o [Git](https://git-scm.com/downloads). Abra o terminal e execute os comandos abaixo.

```sh
git clone https://github.com/andreCLima/Swarm.git
cd Swarm
dotnet run --project tools/ArtificialAnts.Server
```

Abra o [monitor da colônia](http://127.0.0.1:5180/) ou vá direto para a [arena](http://127.0.0.1:5180/arena.html). Se o terminal indicar outra porta, use o endereço exibido. A primeira execução baixa as dependências e cria o banco SQLite local.

O modo 3D usa WebGL 2. A vista 2D também funciona em navegadores sem esse recurso. Mantenha o servidor na máquina local, pois os controles são compartilhados e dispensam login. Para encerrar, pressione **Ctrl+C** no terminal.

## Primeira disputa

1. Abra **Competição** e escolha o mapa **Passagens**.
2. Selecione **Corrida por alimento**. Coloque **Regras** nas vermelhas e **Híbrido** nas azuis.
3. Use a semente `123456` e `500` ticks por partida. Cada partida corresponde a 50 segundos no relógio das formigas.
4. Marque **Trocar os lados na volta** e deixe **Evitar rivais ao explorar** desmarcado.
5. Clique em **Iniciar nova competição**. Alterne entre **2D** e **3D** e confira a soma das entregas em **Resultados**.

> A arena mantém o placar em memória. Use **Baixar resultados** antes de iniciar outra competição ou desligar o servidor. O histórico do modo individual fica separado.

<details>
<summary><strong>Ver a arena 2D, a vista 3D e o placar desse experimento</strong></summary>

![Mapa com trilhas de alimento, posições dos dois ninhos e placar das partidas de ida e volta](docs/arena.png)

![Dois formigueiros vistos em 3D. As formigas vermelhas e azuis cruzam passagens entre rochas para alcançar o centro do mapa.](docs/arena3d.png)

</details>

## O que dá para investigar

| Pergunta | Experimente |
| --- | --- |
| Como uma trilha se forma? | Acompanhe uma formiga com uma folha verde. Ela carrega comida. Ative a camada **Alimento** e observe as pistas deixadas no caminho. |
| Quanto as trilhas ajudam? | No modo individual, compare o mesmo cenário com e sem sensores de feromônio. |
| Qual estratégia se adapta melhor ao terreno? | Compare **Clareira** e **Passagens**. No campeonato, Regras, Neural, Mini-Transformer e Híbrido se enfrentam em 12 partidas. |
| O que muda de uma geração para outra? | Compare seleção e sorteio dos pais no **EXP-005**. Inspecione as características herdadas e as mutações no painel. |
| Uma estratégia vence com frequência? | Repita cenários com várias sementes no laboratório. Exporte os resultados em CSV, JSON ou Markdown. |

| Monitor da colônia | Painel científico |
| :---: | :---: |
| [![Mapa 2D, trilhas e controles](tools/ArtificialAnts.Server/wwwroot/manual/playwright-2d.png)](tools/ArtificialAnts.Server/wwwroot/manual/playwright-2d.png) | [![Gráfico de diversidade genética, mapa e gerações](tools/ArtificialAnts.Server/wwwroot/manual/playwright-genetica.png)](tools/ArtificialAnts.Server/wwwroot/manual/playwright-genetica.png) |

## Como funciona

Cada formiga toma decisões a partir do que percebe perto dela. O motor em C# calcula movimentos, energia, coleta, nascimentos e mortes. Quando várias formigas chegam à mesma fonte no mesmo passo, o motor reúne os pedidos antes de distribuir o alimento. Uma unidade só pode ser coletada uma vez.

Os dois ninhos compartilham as fontes e o relógio. Cada um tem estoque, população e trilhas próprios. Na volta, as estratégias trocam de posição e cada lado mantém sua sequência de sorteios. Veja as [regras da arena](docs/adr/ADR-016-Competicao.md).

### Executar sem abrir o navegador

```sh
dotnet run -c Release --project tools/ArtificialAnts.Cli -- simulate experiments/exp-002.json --map maps/double-bridge.json --ticks 1200 --seed 123456 --db artifacts/demo.db
```

Para conferir a reprodução, compare o campo `Estado` ao repetir o comando na mesma versão e no mesmo ambiente. O [ensaio de escala](docs/FASE-13.md) registra medições de 500 a 10.000 formigas, com o motor isolado da interface e do banco.

### Testes

```sh
dotnet build ArtificialAnts.sln -c Release
dotnet test ArtificialAnts.sln -c Release --no-build
```

Para testar a interface, instale também o [Node.js 24](https://nodejs.org/) e execute os comandos abaixo após a compilação em Release.

```sh
npm install
npm run browser:install
npm test
npm run test:e2e
```

O Playwright inicia um servidor temporário com banco em memória. No Windows com Edge instalado, é possível pular a instalação do Chromium. Consulte o [guia técnico](GUIA-TECNICO.md) para outras opções.

## Para explorar o projeto

- [Manual ilustrado](tools/ArtificialAnts.Server/wwwroot/manual/Swarm-v1.pdf) e [guia da competição no servidor local](http://127.0.0.1:5180/manual/competicao.html)
- [Editor de mapas](docs/MAPAS.md) e [laboratório de experimentos](docs/FASE-12.md)
- [Arquitetura](docs/ARCHITECTURE-V1.0.md), [decisões técnicas](docs/adr/) e [especificação](ArtificialAntColony-Spec-v1.0.md)
- [Como contribuir](AGENTS.md) · Ao relatar um problema na simulação, inclua o mapa, a estratégia, a semente e o tick em que ele apareceu.
