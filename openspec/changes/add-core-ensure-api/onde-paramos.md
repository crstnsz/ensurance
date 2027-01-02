# Onde paramos

> Ponto de retomada da change. Leia no início de cada sessão, junto com `git log --oneline | head`. Mantenha curto:
> ao encerrar uma sessão com trabalho pela metade, atualize as seções abaixo (o histórico fica no `proposal.md` e
> nas revisões).

**Atualizado em**: 2027-01-01

## Estado
- Tasks 1.1 a 1.4 implementadas pelo ciclo, com commit.
- Task 1.5 (Stryker, sem teste) concluída: 47 testes, 76 de 76 mutantes mortos, resultado em `mutacao/1.5.md`.
- Task 2.1 implementada: `.Critical()` em `RuleModifiers` (design D10), com teste de propriedade em CsCheck.
- Task 2.2 implementada: `Modify` em cadeias não anuláveis, com commit.
- Task 2.2.1 implementada: `Filled` crítico por natureza, sem trocar o null (design D25).
- Task 2.3 implementada: `Modify` em cadeias que podem ser null, com seis sobrecargas (design D11).
- Task 2.4 implementada: analisador `ENS001` em `src/Ensurance.Analyzers`, dentro do `.nupkg` (design D17); 79 testes
  passando.
- Task 2.5 (sem teste): guia em `docs/` (críticos e ramos, `Modify`, null e `ENS001`), com os exemplos compilados e
  executados.
- Task 2.6 (sem teste): teste de mutação da seção 2, com 14 testes novos; biblioteca 85 de 86, analisador 21 de 25, os
  sobreviventes justificados em `mutacao/2.6.md`.
- Task 3.2 implementada: `Member` em `BranchExtensions`/`BranchValueExtensions` (D10), ramo do filho em `MemberBranch`,
  normalização do seletor em `SelectorPath` (D1), argumento null recusado na entrada (D21) e teste de propriedade com
  árvores aleatórias; 117 testes passando.
- Task 3.3 implementada: `Each(seletor, regras)` (D26) em `BranchExtensions`/`BranchValueExtensions`, itens percorridos em
  `ItemBranches`; 128 testes passando.
- Task 3.4 implementada: `When` em `BranchExtensions`, aplicado ao mesmo valor por `Rules.ApplyWhen` (D14), com argumento
  null recusado na entrada (D21); 136 testes passando.

## Próxima ação
A task **3.5** (sem teste): guia dos ramos em `docs/`.

## Pendências
- Dos pareceres da 3.4 (`3.4-testes-*.md`, `3.4-codigo-1.md`):
  - Para a 3.6, conferidos só à mão: `When` sobre valor null (inclusive `int?`) não roda o predicado; o predicado não roda
    depois de um crítico do próprio valor nem de um `Modify` cancelado; `.Critical()` depois do `When` não compila.
  - Para a 3.6: no `When` com argumento null depois de um crítico, conferir o `ParamName` e que o predicado não roda.
  - O D10 não cita o `When` em `BranchExtensions`.
  - A spec não diz que os argumentos das regras de dentro de um `When`, `Member` ou `Each` pulado não são conferidos (só o
    D21 diz).
- Dos pareceres da 3.3 (`3.3-testes-1.md`, `3.3-codigo-1.md`), adiado para a 3.6 pelo usuário:
  - Falta teste de regras null no `Each` com a coleção null.
  - Falta teste de que um crítico num item não para o `That` pai nem o `Modify` (conferido só à mão).
  - Falta teste de alocação do `Each`. Medido à mão em Release: 0 B com `List<T>` e array, 40 B com `HashSet<T>`.
- Dos pareceres da 3.2 (`3.2-testes-*.md`, `3.2-codigo-*.md`), sem decisão do usuário:
  - A tarefa não cita "Ordem dos erros", "Alocação só no erro", "Código do usuário sempre sobe" nem "Argumentos inválidos
    lançam exceção".
  - O risco do ternário no D1 não cita a exceção do `??`; falta teste para `x.Itens??[]`.
  - O `?` de um tipo anulável em `string?[]` some do `Path` (`x.Itens as string?[]`): o risco do D1 só cita o ternário.
  - Para a 3.6: faltam testes de alocação e de exceção no seletor do `Member`.
  - Para a 3.6: `NotNull()` num membro `int?`.
  - Para a 3.6: argumento null no `Member` depois de um crítico, nas sobrecargas de referência e de tipo-valor anulável.
  - Para a 3.6: `Member` num segundo `That` depois de um `NotNull` que falhou.
  - "Critical antes de qualquer regra" (`CS1929`) ficou sem teste próprio: não tem cenário na spec.
- Dos pareceres da 3.1 (`3.1-testes-*.md`, `3.1-codigo-*.md`), sem decisão do usuário:
  - `x => x` e `x => x[0].Nome` usam o corpo inteiro (D1), mas a spec "Caminho dos membros" pode ser lida de outro jeito.
  - Sem definição no D1: seletor que não é lambda, espaço antes de `[`, tipo de retorno explícito ou atributo no lambda,
    `@x` e aspas aninhadas em string interpolada.
- Da 2.5, sem decisão do usuário: o `README.md` e o XML doc do `Modify` usam `\d` antes do `int.Parse`, mas `\d` aceita
  dígitos de outros alfabetos (`"٣"`), e o `int.Parse` lança `FormatException`. O guia usa `[0-9]`.
- Dos pareceres da 2.4 (`2.4-testes-1.md`, `2.4-codigo-1.md`, `2.4-codigo-2.md`), sem decisão do usuário:
  - Sem cenário nem teste, conferidos só à mão com o pacote: atribuição com `?.` (não acusa); descarte com `?.`, com
    `await` e em lambda `void` (acusa); `Valid<T>`; métodos e regras do dev; tipo alheio com o mesmo nome (não acusa).
  - O cenário "Regra descartada dentro do lambda" não diz o que acontece com o retorno externo.
  - Não acusados: genérico restrito a `EnsureResult<X>`, tupla de resultados e `Task` sem `await`.
  - O analisador também olha código gerado (por causa do Razor); falta registrar no D17.
  - Pacote: testar que o analisador não vira dependência; o caminho `bin/...` no `Ensurance.csproj` é fixo.
  - A 9.1 não cita o `ENS001` depois do `Combine`.
- Dos pareceres da 2.2.1 (`2.2.1-testes-1.md`, `2.2.1-codigo-1.md`), sem decisão do usuário: nota em `mutacao/1.5.md`
  sobre o teste renomeado; `Rules.Value`/`HasValue` como `private`; cenário para "o valor não é substituído"; citar o
  `Filled` em "WithMessage em regras críticas por natureza" (ensure-errors).
- Dos pareceres da 2.2 (`2.2-testes-1.md`, `2.2-codigo-1.md`), sem decisão do usuário:
  - O comentário sobre o `Positive` em `ModifyCancellationTests` está errado: ele ignoraria a falta de valor.
  - Faltam cenários: cadeia que começa em tipo-valor, tipo-valor para referência, erros antes e depois do `Modify`.
- Açúcar sintático para a mensagem do `Must` (design D16): avaliar depois do núcleo pronto.
- Depois da v1 (design D22): argumentos de regras do dev como placeholders; nomes automáticos para APIs.
- Ambiente: revisar o peso do ciclo depois das 3–4 primeiras tasks (pelos pareceres); hook de parada que força uma
  volta extra quando a skill manda parar; permissões do `openspec`; verificação de formatação depois da task 1.1.
- Antes de publicar: confirmar o ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*`.
- Antes de publicar: tirar o caminho local das DLLs (elas guardam o caminho completo do `.pdb`, com o usuário da
  máquina), com `ContinuousIntegrationBuild=true` ou `PathMap`, e conferir as DLLs do `.nupkg`.
- `InRange` com limite null não tem teste (`mutacao/1.5.md`).
