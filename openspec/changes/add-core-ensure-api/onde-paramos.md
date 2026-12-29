# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2026-12-29

## Estado
- Tasks 1.1 a 1.4 implementadas pelo ciclo, com commit.
- Task 1.5 (Stryker, sem teste) concluída: 47 testes, 76 de 76 mutantes mortos, resultado em `mutacao/1.5.md`.
- Task 2.1 implementada: `.Critical()` em `RuleModifiers` (design D10), com teste de propriedade em CsCheck.
- Task 2.2 implementada: `Modify` em cadeias não anuláveis, 63 testes passando. O `Filled` ainda é o antigo (item 1).

## Próxima ação
Antes da 2.3, aplique as duas decisões abaixo nas specs, no design e no `tasks.md`.
1. **Decidido pelo usuário em 2026-12-29: `Filled` é crítico por natureza.** É o `NotNull` das strings: com null, `""` ou
   espaços, para o ramo, porque quem usa só precisa saber que o valor não está preenchido. A troca do null por `""` sai.
   Ainda não aplicado:
   - Specs, design e uma task nova antes da 2.3, em commit próprio (o `iniciar` exige árvore limpa): "Regra Filled",
     "Gravidade das regras", o cenário de `ensure-errors` com `Filled` e `IsCritical = false`, e os demais textos que
     citam o `Filled` como normal.
   - Pelo `/ciclo`, na task nova: a regra `Filled`, `Rules.ReplaceNull`, `FilledTests`, `ThatBranchTests` e `ChainModel`.

2. **Decidido pelo usuário em 2026-12-29: `Modify` que devolve null não lança nem vira erro.** O null segue na cadeia, e
   cabe ao dev testá-lo: `.Modify(x => x ?? value!).That(v => v.NotNull()).Modify(...)` precisa poder ser escrito. O
   código atual já se comporta assim (conferido com protótipo). Falta escrever na spec do `Modify`, no mesmo commit do
   item 1, e um cenário com teste na 2.3.

## Pendências
- Dos pareceres da 2.2 (`2.2-testes-1.md`, `2.2-codigo-1.md`), sem decisão do usuário:
  - Cadeia cancelada: o lambda do `That` roda, mas as regras são puladas. Recomendado manter e esclarecer na spec.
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
- Sugestão S2 de `pareceres/1.4-codigo-2.md`: corrigir o comentário do `!` em `EnsureExtensions.cs` no
  próximo ciclo que tocar o arquivo.
- `InRange` com limite null não tem teste (`mutacao/1.5.md`).
