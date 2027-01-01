# Estudo: desenvolvimento com IA em 2027

> Análise de 2026-12-31, feita sobre o repositório e a documentação oficial da época. As prioridades são julgamento, não
> recomendação da documentação. Algumas páginas longas foram lidas só em parte ou por resumo: confira os detalhes antes
> de configurar algo.

**Resumo:** o projeto já pratica especificação, controle e revisão do trabalho de um agente. Falta medir se o processo
funciona, rodá-lo com segurança sem supervisão e construir agentes em .NET.

## O que o projeto usa hoje

| Prática | No Ensurance |
|---|---|
| Especificação antes do código | OpenSpec, com 14 tarefas feitas e 43 pendentes |
| Regras impostas por código | `ciclo.py`, hooks e testes congelados por hash |
| Revisor independente | agente `validador`, só leitura, em Sonnet |
| Contexto controlado | `CLAUDE.md` curto, leitura por partes, uma tarefa por sessão |
| Verificação forte | CsCheck, Stryker, analisador Roslyn próprio, avisos como erro |
| **Ausentes no repositório** | CI, evals, `.mcp.json`, sandbox configurado |

### O que os pareceres mostram

O validador reprovou 18 dos 37 pareceres, com 23 bloqueantes. Classificação aproximada, pelo início de cada um:

- **Cerca de 10 de comportamento**: cultura no `RegexCache`, `??=` no `ENS001`, normalização no `SelectorPath`.
- **3 de testes fracos**: passariam com código errado.
- **Cerca de 10 de forma, regra ou escopo**: ternário aninhado, método privado em classe de extensão.

O validador vale a pena, mas parte do trabalho dele poderia ser de um analisador. Há também cerca de 90 sugestões e 110
dúvidas, todas decididas pelo usuário: esse é o gargalo do processo.

## O que aprender, em ordem

### 1. Evals (a maior lacuna)

Hoje não dá para saber se trocar o modelo ou uma linha do `validador.md` melhora ou piora o resultado.

- Começar com [20 a 50 tarefas simples tiradas de falhas reais][evals]. Os 23 bloqueantes são quase isso.
- O commit só vem depois da correção, então os defeitos precisam ser reintroduzidos.
- Incluir casos corretos, para medir alarme falso.
- Estudar: tipos de avaliador (código, modelo, humano), `pass@k` e `pass^k`, calibração de um LLM como juiz.

### 2. Calibrar a revisão

Um revisor encarregado de achar problemas [sempre acha algum][praticas].

- Passar as regras mecânicas (F2, R2, parte da R10) para Roslyn ou testes de arquitetura.
- Deixar o agente só com o que exige julgamento.

### 3. Execução sem supervisão e segurança

- [`claude -p`][headless] com saída JSON e limites de turnos e custo; [GitHub Actions][actions]. Começar por um CI comum,
  com build e testes.
- O [sandbox do Bash][sandbox] não é uma fronteira de segurança. Para isolar de verdade, contêiner ou VM.
- [Injeção indireta de prompt][injecao], sobretudo com servidores MCP que trazem conteúdo externo.

### 4. Construir agentes em .NET

- O pacote [`Anthropic`][csharp] é o SDK oficial de C# e implementa `IChatClient`.
- A documentação do Agent SDK só cita CLI, Python e TypeScript. Em .NET: `IChatClient` ou `claude -p`.
- Estudar: loop de ferramentas, saídas estruturadas, cache de prompt e compactação.

### 5. MCP: de usuário a autor

O protocolo mudou bastante na [revisão 2026-07-28][mcp]:

- Não há mais sessão nem handshake.
- Roots, Sampling e Logging estão obsoletos.
- O [SDK C# 2.0][mcp-csharp] já segue esse modelo.

Estudar: desenho de boas ferramentas, autenticação e teste do servidor.

### 6. Orquestração em paralelo (por último)

[Workflows][workflows] e equipes de agentes servem para auditorias e migrações grandes, e gastam mais tokens. Aqui só
aumentariam a fila que espera pela revisão do usuário.

## Plano para o primeiro trimestre de 2027

- [ ] **Janeiro**: CI (build e testes) e 20 casos de eval para o validador.
- [ ] **Fevereiro**: regras mecânicas em Roslyn; comparar Sonnet e Opus com os evals.
- [ ] **Março**, uma das opções:
  - Transformar o `/ciclo` em plugin. O [`claude plugin eval`][plugin-evals] avalia plugins e não carrega o `.claude/`
    do projeto.
  - Refazer o validador como aplicativo .NET, para praticar o item 4.

## Onde não gastar tempo

Truques de prompt e comparação de cada modelo novo: com evals, uma rodada responde. Investir em C#, design de API e
leitura crítica, que sustentam as decisões que o agente não consegue tomar.

[evals]: https://anthropic.com/engineering/demystifying-evals-for-ai-agents
[praticas]: https://code.claude.com/docs/en/best-practices.md
[headless]: https://code.claude.com/docs/en/headless.md
[actions]: https://code.claude.com/docs/en/github-actions.md
[sandbox]: https://code.claude.com/docs/en/sandboxing.md
[injecao]: https://platform.claude.com/docs/en/test-and-evaluate/strengthen-guardrails/mitigate-jailbreaks.md
[csharp]: https://platform.claude.com/docs/en/cli-sdks-libraries/sdks/csharp.md
[mcp]: https://modelcontextprotocol.io/specification/2026-07-28/changelog
[mcp-csharp]: https://devblogs.microsoft.com/dotnet/announcing-v20-of-the-official-mcp-csharp-sdk/
[workflows]: https://code.claude.com/docs/en/workflows.md
[plugin-evals]: https://code.claude.com/docs/en/plugin-evals.md
