# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2026-12-24

## Estado
- Specs, design (D1–D21) e tasks escritos; `openspec validate add-core-ensure-api --strict` passa.
- Nenhuma task implementada.
- Ambiente pronto: ciclo com fase REFATORAR, regras de código, validador independente (agente só leitura, Sonnet),
  commit por task, uma task por sessão, leitura por índice e arquivos do ciclo protegidos por estado.

## Próxima ação
Os itens 1 a 7, 10, 11, 19 e 20 de `review-2026-12-23.md` estão resolvidos (design D11 a D21 e `tasks.md` reordenado). Faltam as
ambiguidades (B: 8, 9 e 12–17) e os pontos cegos (C: 18 e 21–25), e depois as correções mecânicas (D). Nada mais
bloqueia as tasks 1.1 a 2.5; o item **24** (normalização) precisa estar resolvido antes da 3.1.

## Pendências
- Açúcar sintático para a mensagem do `Must` (design D16): avaliar depois do núcleo pronto.
- Revisão de 2026-12-23: itens 8, 9, 12–18 e 21–25 e textos desatualizados (seção D).
- Ambiente: revisar o peso do ciclo depois das 3–4 primeiras tasks (pelos pareceres); hook de parada que força uma
  volta extra quando a skill manda parar; permissões do `openspec`; verificação de formatação depois da task 1.1.
- Cabeçalho de `.claude/ciclo/regras-de-codigo.md` ainda diz "Rascunho": o usuário troca para "Vigente" ao terminar
  de revisar.
- Antes de publicar: confirmar o ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*`.
