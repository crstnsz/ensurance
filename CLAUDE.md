# Ensurance (ensure-that)

Biblioteca de guard/validação para .NET 10. Escreva código, specs e mensagens em pt-BR; identificadores em inglês.

# Onde retomar
- Comece cada sessão pelo `onde-paramos.md` da change ativa (`openspec/changes/<change>/`) e pelo `git log`.
- Ao encerrar uma sessão com trabalho pela metade, atualize esse arquivo (curto; o histórico fica no `proposal.md`).

# Fluxo
- Requisitos vivem no OpenSpec (`openspec/changes/<change>/`): proposal, design, specs e tasks.
- Toda tarefa de código é implementada pela skill `/ciclo`, nunca pela `openspec-apply-change`:
  testes → validador → congela → código → refatora → validador → revisão do usuário → verifica → commit.
  - Regras de código: `.claude/ciclo/regras-de-codigo.md`. Validador: agente `.claude/agents/validador.md`.
  - Os hooks em `.claude/settings.json` bloqueiam código de produção fora do ciclo e testes congelados.
- Os arquivos do ciclo (`.claude/ciclo/`, `.claude/skills/ciclo/`, `.claude/agents/`, `.claude/settings*.json`) só o
  usuário altera: prepare a versão nova no scratchpad e peça para ele copiar. O `iniciar` exige esses arquivos
  commitados.
- `descongelar` e `concluir-sem-teste` são decisões do usuário: peça, não contorne.
- Decisões de spec, design ou ambiente: uma por vez, com 2–3 opções e uma recomendação. Prefira regras sem exceções.

# Comandos
- Testes: `dotnet test` (configurado em `.claude/ciclo/ciclo.json`)
- Estado do ciclo: `python3 .claude/ciclo/ciclo.py status`
- Validar a change: `openspec validate <change> --strict`

# Layout
- Produção em `src/**`; testes em `tests/**` (padrões em `.claude/ciclo/ciclo.json`).
