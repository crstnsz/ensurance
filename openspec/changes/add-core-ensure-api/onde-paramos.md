# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2026-12-29

## Estado
- Tasks 1.1 a 1.4 implementadas pelo ciclo, com commit.
- Task 1.5 (Stryker, sem teste) concluída: 47 testes, 76 de 76 mutantes mortos, resultado em `mutacao/1.5.md`.
- Task 2.1 implementada: `.Critical()` em `RuleModifiers` (design D10), com teste de propriedade em CsCheck.
- Task 2.2 implementada: `Modify` em cadeias não anuláveis, com commit.
- Task 2.2.1 implementada: `Filled` crítico por natureza, sem trocar o null (design D25).
- Task 2.3 implementada: `Modify` em cadeias que podem ser null, com seis sobrecargas (design D11); 74 testes passando.

## Próxima ação
Pelo `/ciclo`, a task **2.4** (analisador `ENS001`, design D17).

## Pendências
- Para a 2.6 (decidido pelo usuário; pareceres `2.3-testes-2.md` e `2.3-codigo-1.md`): testar o `Modify` em cadeia
  anulável depois de um crítico, com valor presente nas saídas e entradas de tipo-valor anulável, e com uma exceção na
  transformação, que deve subir (o cenário "Exceção no Modify" só cobre a cadeia com `NotNull()`).
- Dos pareceres da 2.2.1 (`2.2.1-testes-1.md`, `2.2.1-codigo-1.md`), sem decisão do usuário: nota em `mutacao/1.5.md`
  sobre o teste renomeado; `Rules.Value`/`HasValue` como `private`; cenário para "o valor não é substituído"; citar o
  `Filled` em "WithMessage em regras críticas por natureza" (ensure-errors).
- Dos pareceres da 2.2 (`2.2-testes-1.md`, `2.2-codigo-1.md`), sem decisão do usuário:
  - Sem teste: `NotNull`/`Filled` e um segundo `Modify` depois de um cancelado (candidatos para a 2.6). O comentário
    sobre o `Positive` em `ModifyCancellationTests` está errado.
  - `UserCodeExceptionTests` usa `Action` e descarta o resultado: pode quebrar com o `ENS001` da 2.4.
  - Faltam cenários: cadeia que começa em tipo-valor, tipo-valor para referência, erros antes e depois do `Modify`.
- Dois testes de `ModifierPlacementTests` estão com `Skip`; a task 3.2 o retira.
- Açúcar sintático para a mensagem do `Must` (design D16): avaliar depois do núcleo pronto.
- Depois da v1 (design D22): argumentos de regras do dev como placeholders; nomes automáticos para APIs.
- Ambiente: revisar o peso do ciclo depois das 3–4 primeiras tasks (pelos pareceres); hook de parada que força uma
  volta extra quando a skill manda parar; permissões do `openspec`; verificação de formatação depois da task 1.1.
- Antes de publicar: confirmar o ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*`.
- `InRange` com limite null não tem teste (`mutacao/1.5.md`).
