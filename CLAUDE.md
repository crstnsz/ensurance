# Ensurance (ensure-that)

Biblioteca de guard/validação para .NET 10. Escreva código, specs e mensagens em pt-BR; identificadores em inglês.

# Fluxo
- Requisitos vivem no OpenSpec (`openspec/changes/<change>/`): proposal, design, specs e tasks.
- Toda tarefa de código é implementada pela skill `/ciclo`: testes → falham → congela → código → passam → marca.
  Os hooks em `.claude/settings.json` bloqueiam código de produção fora do ciclo e testes congelados.
- `descongelar` e `concluir-sem-teste` são decisões do usuário: peça, não contorne.

# Comandos
- Testes: `dotnet test` (configurado em `.claude/ciclo/ciclo.json`)
- Estado do ciclo: `python3 .claude/ciclo/ciclo.py status`

# Layout
- Produção em `src/**`; testes em `tests/**` (padrões em `.claude/ciclo/ciclo.json`).
