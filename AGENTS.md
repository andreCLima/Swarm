# Repository Guidelines

## Escopo e estrutura

Leia a [especificação](ArtificialAntColony-Spec-v1.0.md), a [arquitetura](docs/ARCHITECTURE-V1.0.md) e as decisões em `docs/adr/` antes de alterar código. Identifique a fase autorizada na seção 37 da especificação e preserve os contratos públicos. As fases 0 a 12 têm implementação. Consulte a auditoria complementar em `docs/FASE-13.md`.

Mantenha as regras e os tipos em `src/ArtificialAnts.Core/`. A entrada pela linha de comando e os logs ficam em `tools/ArtificialAnts.Cli/`. Coloque configurações reproduzíveis em `experiments/` e testes em `tests/`. O runtime compartilhado e o servidor ficam em `tools/`.

## Compilação e testes

Execute na raiz de `swarm/` com SDK compatível com net10.0, runtime .NET 10 e Node.js 24.

- `dotnet build ArtificialAnts.sln` restaura e compila a solução.
- `dotnet test ArtificialAnts.sln --no-build` executa a suíte xUnit após a compilação.
- `dotnet run --project tools/ArtificialAnts.Cli -- validate experiments/foundation.json` verifica o exemplo e informa o hash.
- Para os testes web, use `npm.cmd install`, `npm.cmd test`, `dotnet build ArtificialAnts.sln -c Release` e `npm.cmd run test:e2e`. Veja as opções de navegador no README.

## Convenções de código

Use quatro espaços, namespaces no escopo do arquivo, PascalCase para tipos e métodos e camelCase para parâmetros e variáveis locais. Mantenha referências anuláveis habilitadas. Evite dependências externas no Core. Documente mudanças arquiteturais em um ADR.

## Reprodutibilidade

Crie testes junto das alterações. Nomeie cada teste pelo comportamento observado, como `RejectsInvalidFields`. Cubra limites e entradas inválidas. Ao mudar a serialização, investigue divergências do hash de referência e documente o impacto na versão do esquema. Centralize os sorteios em `IRandomSource` quando a simulação exigir aleatoriedade.

## Contribuições

Use branches `feature/*` para tarefas isoladas. Prefira commits pequenos com assunto no imperativo. No pull request, informe a fase, o objetivo, as decisões afetadas e os resultados de build e testes. Vincule a tarefa correspondente quando existir. Registre limitações e simplificações experimentais.
