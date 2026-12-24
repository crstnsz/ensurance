# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2026-12-24

## Estado
- Specs, design (D1–D14) e tasks escritos; `openspec validate add-core-ensure-api --strict` passa.
- Nenhuma task implementada.
- Ambiente pronto: ciclo com fase REFATORAR, regras de código, validador independente (agente só leitura, Sonnet),
  commit por task, uma task por sessão, leitura por índice e arquivos do ciclo protegidos por estado.

## Próxima ação
Resolver as decisões de `review-2026-12-23.md` (seção "Plano"), uma por vez. Os itens 1 a 3
estão resolvidos (design D11 a D14). Próximo: item 4, protótipo de alocação (com o item 5, retorno descartado). Os itens **6** (ordem das tasks) e **7** (estado global nos testes) precisam estar
resolvidos antes da task 1.1, senão o ciclo trava.

## Pendências
- Revisão de 2026-12-23: itens 4–25 e textos desatualizados (seção D).
- Ambiente: revisar o peso do ciclo depois das 3–4 primeiras tasks (pelos pareceres); hook de parada que força uma
  volta extra quando a skill manda parar; permissões do `openspec`; verificação de formatação depois da task 1.1.
- Cabeçalho de `.claude/ciclo/regras-de-codigo.md` ainda diz "Rascunho": o usuário troca para "Vigente" ao terminar
  de revisar.
- Antes de publicar: confirmar o ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*`.
