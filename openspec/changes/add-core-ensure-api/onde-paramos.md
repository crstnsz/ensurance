# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2026-12-24

## Estado
- Specs, design (D1–D23) e tasks escritos; `openspec validate add-core-ensure-api --strict` passa.
- Nenhuma task implementada.
- Ambiente pronto: ciclo com fase REFATORAR, regras de código, validador independente (agente só leitura, Sonnet),
  commit por task, uma task por sessão, leitura por índice e arquivos do ciclo protegidos por estado.

## Próxima ação
Os 25 itens de `review-2026-12-23.md` e a seção D estão resolvidos (design D11 a D22, `tasks.md` reordenado).
Começar a implementação: `/clear` e `/ciclo` na task 1.1 (o `iniciar` exige a árvore limpa).

## Pendências
- Açúcar sintático para a mensagem do `Must` (design D16): avaliar depois do núcleo pronto.
- Depois da v1 (design D22): argumentos de regras do dev como placeholders; nomes automáticos para APIs.
- Ambiente: revisar o peso do ciclo depois das 3–4 primeiras tasks (pelos pareceres); hook de parada que força uma
  volta extra quando a skill manda parar; permissões do `openspec`; verificação de formatação depois da task 1.1.
- Cabeçalho de `.claude/ciclo/regras-de-codigo.md` ainda diz "Rascunho": o usuário troca para "Vigente" ao terminar
  de revisar.
- Antes de publicar: confirmar o ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*`.
