# Design

> Status: **em construção** (etapa 3 do plano em `review-2026-12-07.md`). D1–D24 decididos.

## Context

Motivação e escopo: ver `proposal.md` (Why, What Changes). Requisitos: ver as specs `ensure-pipeline`, `ensure-errors`,
`ensure-outcomes` e `ensure-rules`.

Restrições que moldam o design:
- TFM `net10.0` (proposal, Q12), núcleo sem dependências externas.
- Nomes e caminhos vêm do texto do código, capturado pelo compilador (`[CallerArgumentExpression]`), sem `nameof` e
  sem embelezamento.
- Código do usuário sempre sobe: nenhum delegate do usuário é envolvido em `try/catch` pela biblioteca.

## Goals / Non-Goals

**Goals**
- Definir como o texto capturado pelo compilador vira o `Path` dos erros.

**Non-Goals**
- Inferir nomes amigáveis: o `Name` amigável é sempre `o.Name(...)` (proposal, Nomes).

## Decisions

### D1. Path a partir do texto do código (item 8 da revisão)

**Decisão (2026-12-23)**: o `Path` vem **sempre do texto do código**. Se o dev quiser outro nome, informa `o.Name(...)`,
que só troca o `Name` (o `Path` continua sendo o do código). Sem `Expression<>`: o `Member` recebe um `Func<T, TM>` e um
parâmetro `[CallerArgumentExpression]` com o texto do seletor.

Comportamento verificado no .NET 10 (SDK 10.0.400):

| Código                      | Texto capturado          |
|-----------------------------|--------------------------|
| `a.Ensure()`                | `a`                      |
| `(a + 1).Ensure()`          | `a + 1` (o compilador já remove os parênteses externos) |
| `x => x.Entrega?.Cep`       | `x => x.Entrega?.Cep`    |
| `x => x!.Nome`              | `x => x!.Nome`           |
| `(x) => x.Nome`             | `(x) => x.Nome`          |
| `static x => x.Nome`        | `static x => x.Nome`     |
| `(Foo x) => x.Nome`         | `(Foo x) => x.Nome`      |
| `x =>   x .Nome`            | `x =>   x .Nome`         |

Normalização do seletor, feita **só quando há erro** (o texto bruto é guardado; ver Risks):
1. Remove o modificador `static` e a lista de parâmetros (`x`, `(x)`, `(Foo x)`) até o `=>`; o que sobra é o corpo.
2. Remove os espaços em branco só em volta de `.`, `?.` e `!.` (e nas pontas). O resto fica como está: `x.Nome as string`
   não vira `Nomeasstring`, e literais não mudam (revisto em 2026-12-24, item 24 da revisão).
3. Se o corpo começa com o parâmetro seguido de um acesso a membro (`.`, `?.`, `!.`), remove o parâmetro e o acesso.
   Senão, usa o corpo inteiro (proposal: `x => Calcula(x)` → `Calcula(x)`).
4. No restante do corpo, os operadores de null somem antes de `.`, antes de `[` e no fim: `x => x.Entrega?.Cep` →
   `Entrega.Cep`, `x => x.Itens![0]` → `Itens[0]`, `x => x.Entrega!` → `Entrega` (revisto em 2026-12-29: o `Path` não
   muda conforme o compilador exija ou não o `!`).

**Alternativas descartadas**
- `Expression<Func<T, TM>>`: dá a árvore pronta, mas compilar a expressão custa caro a cada chamada e alocaria no
  caminho válido.
- Usar o texto bruto sem normalizar: geraria paths como `Entrega?.Cep` e `x =>   x .Nome`, que mudam conforme o
  estilo de quem escreve.

### D2. Regras de string e de coleção com o mesmo nome (item 15 da revisão)

**Decisão (2026-12-23)**: as regras são métodos de extensão da classe de regras (`Rules<T>`), não do valor. As regras de
string são escritas sobre `Rules<string>` (não genéricas), e as de coleção são genéricas com restrição
(`NotEmpty<C>(this Rules<C>) where C : IEnumerable`, `Contains<C, I>(this Rules<C>, I) where C : IEnumerable<I>`).

Verificado no .NET 10: para `Rules<string>`, o compilador prefere a sobrecarga não genérica de string, sem ambiguidade:

| Chamada sobre `Rules<string>` | Resolve para |
|-------------------------------|--------------|
| `NotEmpty()`                  | regra de string |
| `Contains("b")`               | regra de string (substring, ordinal por padrão) |
| `Contains('a')`               | regra de coleção (`char`), aceita |
| `MinCount(2)`                 | regra de coleção, **bloqueada** (abaixo) |

A família `Count` (`Count`, `NotCount`, `MinCount`, `MaxCount`, `CountInRange`) duplicaria a família `Length` sobre
string. Ela é bloqueada com sobrecargas em `Rules<string>` marcadas com `[Obsolete("Em string, use MinLength.", error: true)]`:
elas vencem a resolução e geram o erro `CS0619` com a regra certa. As demais regras de coleção (`Contains(char)`,
`Each`, `DoesNotContainDuplicate`, `DoesNotContainNull`) continuam disponíveis sobre string, caractere a caractere.

Com o marcador do D3, as regras de string passam a ser `NotEmpty<N>(this Rules<string, N>)` e as de coleção
`NotEmpty<C, N>(this Rules<C, N>)`. Verificado de novo: a de string continua vencendo (é a mais específica), e o
bloqueio com `[Obsolete(error: true)]` continua gerando o `CS0619`.

**Alternativas descartadas**
- Nomes diferentes para coleção (`NotEmptyCollection`, `ContainsItem`): sem ambiguidade, mas a API fica mais feia, e a
  ambiguidade não existe na prática.
- Liberar a família `Count` sobre string e só documentar: dois jeitos de dizer a mesma coisa confundem quem lê.

### D3. Marcador de nullability nas regras (item 16 da revisão)

**Decisão (2026-12-23)**: a classe de regras tem os parâmetros de tipo `T` e `N` (e `L`, o último passo, do D10): `T` é **sempre o tipo não
anulável** (`string`, `int`), e `N` é um marcador de nullability (nomes provisórios: `MaybeNull` e `NotNull`, tipos
sem instância). `NotNull()` e `Filled()` levam de `Rules<T, MaybeNull>` para `Rules<T, NotNull>`; o `That` escolhe a
sobrecarga pelo tipo devolvido pelo lambda e produz uma cadeia de `T?` ou de `T`.

Protótipo verificado no .NET 10, sem warnings:

```csharp
string  a = entrada.Ensure().That(x => x.NotNull().Cpf()).GetOrThrow();      // string? → string
int     c = idade.Ensure().That(x => x.NotNull().Positive()).GetOrThrow();   // int? → int, sem Modify
string? g = entrada.Ensure().That(x => x.Must(v => v.Length > 0, code: "C", message: m)).GetOrThrow();  // v é string

// regra do dev escrita uma vez, para string e string?
public static Rules<string, N, Step.Must> Cpf<N, L>(this Rules<string, N, L> r) =>
    r.Must(v => v.Length == 11, code: "Cpf", message: new LocalizedMessage("empresa.cpf"));
// regra numérica escrita uma vez, para int, int?, decimal, decimal?...
public static Rules<T, N, Step.Rule> Positive<T, N, L>(this Rules<T, N, L> r) where T : struct, INumber<T>
```

Consequências:
- **Tipos de referência entram sempre como `MaybeNull`**: o C# não distingue `T` de `T?` (referência) por
  sobrecarga (verificado: `CS0121`, chamada ambígua). Sem `NotNull()`/`Filled()`, a saída é anulável, mesmo que a
  entrada seja declarada `string`. É coerente com "campo sem `NotNull` é opcional" e honesto em tempo de execução.
- **Tipos-valor** têm duas entradas, `T?` → `MaybeNull` e `T` → `NotNull`, em classes estáticas diferentes (as
  assinaturas colidiriam na mesma classe).
- **Predicados nunca recebem null**: como nenhum passo roda sobre null, o `Must` recebe `Func<T, bool>` com `T` não
  anulável.
- **A Q1 do proposal muda**: `int?` → `int` não precisa mais de `Modify(x => x.GetValueOrDefault())`.

**Alternativas descartadas**
- `Rules<T>` com a anotação dentro de `T` (`Rules<string?>`): em `Rules<string?>` o predicado recebe `string?`
  (warnings); uma regra personalizada para string precisa de duas versões (uma sobrecarga gera `CS8620`, duas geram
  `CS0121`); `int?` continua precisando de `Modify`.
- Duas sobrecargas de `Ensure` para `string` e `string?`: impossível, a chamada fica ambígua.

### D4. Tipos numéricos e enums `[Flags]` (item 22 da revisão)

**Decisão (2026-12-23)**:
- As regras numéricas (`Zero`, `Positive`, `Negative` e afins) são escritas uma vez sobre `INumber<T>` (generic math),
  com o marcador do D3: `Positive<T, N>(this Rules<T, N>) where T : struct, INumber<T>`. Isso cobre `int`, `long`,
  `decimal`, `double`, `Half`, `BigInteger`... e os anuláveis, sem uma sobrecarga por tipo.
- `Defined()` num enum `[Flags]` aceita qualquer combinação de membros definidos e falha se sobrar algum bit que não
  pertence a nenhum membro; o `0` só é aceito se houver um membro `0` (D22). Implementação: a máscara (OR de todos os membros) é calculada uma vez por tipo de enum e
  guardada num cache estático genérico; a regra verifica `(valor & ~máscara) == 0`.

**Alternativa descartada**: `Enum.IsDefined` puro, que rejeita combinações válidas como `Leitura | Escrita`.

### D5. Regex sem backtracking (item 23 da revisão)

**Decisão (2026-12-23)**: um padrão passado como `string` é compilado com `RegexOptions.NonBacktracking`, sem timeout.
Um `Regex` passado pelo dev é usado como está (opções e timeout dele).

Verificado no .NET 10:
- `^(a+)+$` sobre 50.000 letras `a` seguidas de `!`: falha em cerca de 50 ms, sem explosão.
- `(?=a)b` (lookahead) e `(a)\1` (backreference): `NotSupportedException` na construção. A exceção sobe na
  declaração, e o dev passa um `Regex` próprio.

Os `Regex` criados a partir de `string` ficam num cache por padrão (padrão → `Regex`), porque o `Matches(string)` roda a
cada validação e construir um `NonBacktracking` custa caro.

**Cultura (2026-12-24, parecer `1.2-codigo-1`)**: o padrão `string` também usa `RegexOptions.CultureInvariant`. Sem ele,
um padrão com `(?i)` guardava no cache a cultura de quem o usou primeiro: verificado no .NET 10, com a primeira chamada em
`tr-TR`, `(?i)\Aid\z` deixava de casar com `"ID"` também em `pt-BR`. Quem precisa das regras de uma cultura passa um
`Regex` próprio. Descartado: cache por padrão e cultura, em que o mesmo valor passa ou falha conforme a cultura.

**Alternativas descartadas**
- Timeout fixo com o motor padrão: o valor seria arbitrário, e um timeout numa regra embutida não se encaixa na regra
  "código do usuário sobe" (o padrão é do dev, mas o motor e o timeout seriam da biblioteca).
- Impor timeout a um `Regex` pronto: impossível, o timeout é fixado na construção do objeto.

### D6. Zero alocação no caminho válido (item 21 da revisão)

**Decisão (2026-12-23)**: uma cadeia simples (`That` com regras embutidas, terminada em `GetOrThrow()`) não aloca
quando o valor é válido (ver `ensure-pipeline`, Requirement: Zero alocação no caminho válido).

Como chegar lá:
- `Ensuring<T>` e `Rules<T, N>` são `struct`. Eles carregam o valor, o texto capturado pelo compilador (literal, sem
  alocação) e uma referência ao coletor de erros, que começa null.
- O coletor (lista de erros, contexto de ramo) é criado no primeiro erro.
- O coletor é **imutável** (decidido em 2026-12-23, regra F4 das regras de código): cada regra que falha devolve um
  `struct` novo com uma lista nova de erros (`ImmutableArray`/`ImmutableList`), e nenhum `Rules` altera o estado de
  outro. O custo da cópia fica só no caminho do erro, que já pode alocar.
- O `Path` é montado só quando há erro (D15), a partir do texto bruto dos seletores (D1) e dos índices do `Each`.
- Os argumentos dos placeholders sofrem boxing e a mensagem é formatada só quando há erro, no fim do `That` (D15).
- Lambdas que não capturam variáveis (o caso comum em `That(n => n.NotNull())`) são cacheados pelo compilador. Os que
  capturam são código do usuário e alocam por conta dele.
- `ToResult()` aloca o `Valid<T>`/`Invalid<T>`: é o custo da hierarquia fechada de classes (proposal, Q8), aceito.

Verificação: um teste com `GC.GetAllocatedBytesForCurrentThread()` (no ciclo TDD) e um projeto de benchmarks com
BenchmarkDotNet, separado da suíte de testes, para acompanhar a evolução, sem meta numérica rígida na v1.

**Alternativa descartada**: classes para `Ensuring<T>`/`Rules<T, N>`, que é mais simples, mas aloca a cada validação, no
caminho que roda em todo construtor e todo endpoint.

### D7. `.At()` no `Must` e `{Index}` no `Name` (questões 5 e 15 do proposal)

**Decisão (2026-12-23)**:
- `.At(seletor)` é um modificador do `Must` anterior, no estilo do `WithMessage`. Ele recebe o seletor com
  `[CallerArgumentExpression]` e usa **só o texto**, normalizado pelas regras do D1; o delegate nunca é chamado (por
  isso não precisa de proteção de null). Para existir só depois de um `Must`, o `Must` devolve um tipo próprio
  que expõe `.At()` (detalhe na decisão de tipos públicos).
- `{Index}` em `o.Name(...)` é trocado, quando o `Name` do erro é montado, pelo índice do `Each` mais próximo, que o contexto de ramo já
  conhece para montar o `Path` (`[n]`). Fora de um `Each`, fica literal, como os placeholders desconhecidos das
  mensagens.

**Alternativas descartadas**
- Deixar o `Must` entre campos sempre no objeto: a API não consegue mostrar o erro no campo.
- Acrescentar o índice automaticamente a todo `Name` dentro de um `Each`: o dev perderia o controle do texto, contra a
  regra de que o `Name` é responsabilidade dele.

### D8. Itens menores da revisão (7, 11, 12, 13, 14, 17, 18, 25, 26)

**Decisão (2026-12-23)**, aprovada em bloco (requisitos nas specs):
- **7**: `.Critical()`/`.WithMessage()` só compilam logo depois de uma regra. `Member`, `Each` e `When` devolvem um tipo
  sem esses modificadores, e `Must` devolve um tipo que tem também o `.At()` (D7). A forma exata vai para a decisão de
  tipos públicos.
- **11**: `Invalid<T>` tem sempre pelo menos um erro; `Valid<T>`/`Invalid<T>` só são criados pela biblioteca na v1
  (abrir depois não quebra ninguém); `EnsureError` tem construtor público. A `EnsureException` tem uma linha
  `Path: mensagem` por erro na `Message`, e o `ParamName` é o `Path` do primeiro erro.
- **12**: `o.Critical(Scope.Disabled)` não rebaixa o `NotNull` (cenário em `ensure-pipeline`).
- **13**: `Each` aceita qualquer `IEnumerable<T>`; o índice é a ordem de enumeração; sem lambda de opções na v1; a
  enumeração múltipla com outras regras de coleção é documentada.
- **14**: cada cadeia do `Combine` formata as mensagens com a sua própria cultura (consequência da formatação no
  fim de cada `That`).
- **17, 18**: só documentação: a armadilha do `Modify` sem `.Critical()` e o alcance exato do `Sensitive` (só mascara
  `{Value}`).
- **25**: os cenários "não compila" viram testes de compilação com Roslyn (compilar um trecho e verificar o
  diagnóstico).
- **26**: cenários novos de regra composta, de `Filled()` + `MinLength` sobre null (um erro só, D25) e de
  `AddJson` inválido (lança exceção, registro inalterado).

### D9. Limite do `Combine`

**Decisão (2026-12-23)**: no máximo **7 valores** por combinação (fluente e estático), o tamanho de uma `ValueTuple`
sem aninhamento (`TRest` começa no 8º). Para mais, combina-se resultados já combinados ou valida-se um objeto com
`Member`. Pode crescer depois sem quebrar nada.

### D10. Tipos públicos

**Decisão (2026-12-23)**. Namespace único: `Ensurance` (um `using` traz a entrada, as regras e os resultados).

**Marcadores** (tipos abstratos sem instância, só para o compilador):
- nullability (D3): `MaybeNull`, `NotNull`, no namespace raiz. Verificado: não atrapalham os atributos `[NotNull]`,
  `[MaybeNull]` nem `[Required]` (o compilador ignora classes que não são atributos nessa busca);
- último passo (item 7, D7): `Step.None`, `Step.Rule`, `Step.Must`, aninhados na classe estática `Step` para não
  ocupar nomes genéricos no namespace raiz.

**Tipos**

| Tipo | Forma | Papel |
|------|-------|-------|
| `Ensuring<T, N>` | `readonly struct` | cadeia em construção: `That`, `Modify`, `Combine`, `GetOrThrow`, `ToResult` |
| `Rules<T, N, L>` | `readonly struct` | o que o lambda do `That` recebe; regras são extensões sobre ele |
| `RootOptions` / `BranchOptions` | `readonly struct` | lambdas de opções do `Ensure` (com `Culture`) e do `Member`/`Combine` |
| `Scope` | `enum` | `Branch`, `Subtree`, `Disabled` |
| `EnsureResult<T>`, `Valid<T>`, `Invalid<T>` | classes (Q8) | resultado; `EnsureResult.Combine` estático |
| `EnsureError` | `sealed record` | `Name`, `Path`, `Message`, `Code`, `IsCritical` |
| `EnsureException` | `: ArgumentException` | `Errors` |
| `EnsureMessage`, `LiteralMessage`, `LocalizedMessage` | classes | mensagens (tipo base aberto) |
| `IMessageSource` | interface | fonte de mensagens |
| `MessageCatalog` | `static class` | `AddJson` |

**Classes de extensão** (decidido em 2026-12-24, parecer `1.1-codigo-1`): o C# exige uma classe estática pública para
métodos de extensão, então também são públicas, por categoria:
- as da entrada e da saída da cadeia (`EnsureExtensions`: `Ensure`, `ToResult`...), mais de uma quando as assinaturas
  colidem (D3);
- uma por família de regras (`NullRules`, `StringRules`..., regra R1);
- as dos ramos (`BranchExtensions` e `BranchValueExtensions`: `Member`, `Each`), decidida em 2026-12-29. São duas porque as
  assinaturas para membro de referência e de tipo-valor colidem, como na entrada (D3);
- a dos modificadores de regra (`RuleModifiers`: `.Critical()`, `.WithMessage()`, `.At()`), decidida em 2026-12-28. São
  extensões, e não membros de `Rules`, para que um modificador fora do lugar dê `CS1929`.

Uma família nova não exige mudar esta lista. Essas classes só contêm métodos de extensão.

**Último passo (`L`)**, verificado no .NET 10:

| Último passo | Marcador | Modificadores permitidos |
|---|---|---|
| nenhum (início do lambda) ou `Member`/`Each`/`When` | `Step.None` | nenhum |
| uma regra (`MaxLength`, `NotNull`...) | `Step.Rule` | `.Critical()`, `.WithMessage()` |
| um `Must` | `Step.Must` | `.Critical()`, `.WithMessage()`, `.At()` |

- O lambda do `That` (e o do `Member`/`Each`/`When`) recebe `Rules<T, N, Step.None>`. O início e os ramos foram
  fundidos num marcador só porque se comportam igual (nenhum modificador).
- Um modificador fora do lugar não compila (`CS1929`). A mensagem cita os marcadores
  (`"Rules<string, MaybeNull, Step.None>" não contém uma definição para "Critical"...`), e a documentação explica esse erro.
- Uma regra do dev é genérica no marcador de nullability e no último passo:

```csharp
// com Must: devolve Step.Must (aceita .Critical() e .At())
public static Rules<string, N, Step.Must> Cpf<N, L>(this Rules<string, N, L> r) =>
    r.Must(v => CpfValidator.IsValid(v), code: "Cpf", message: new LocalizedMessage("empresa.cpf"));

// composta de regras: devolve Step.Rule; um .Critical() depois dela vale só para a ÚLTIMA regra interna
public static Rules<string, N, Step.Rule> Cep<N, L>(this Rules<string, N, L> r) =>
    r.LengthInRange(8, 9).Matches(@"\A\d{5}-?\d{3}\z");

// validação de um tipo inteiro: devolve Step.None, então nenhum modificador compila depois dela
public static Rules<Endereco, N, Step.None> Endereco<N, L>(this Rules<Endereco, N, L> r) =>
    r.Member(x => x.Cep, c => c.Filled().Cep()).Member(x => x.Cidade, c => c.Filled());
```

**`Modify` e null** (revisto em 2026-12-24): numa cadeia `MaybeNull`, o `Modify` recebe o null (`Func<T?, TOut>`), para
permitir `Modify(x => x ?? "padrão")`; ver D11.

**Alternativa descartada**: verificar o item 7 em tempo de execução (exceção na primeira execução), com `Rules<T, N>`
de dois parâmetros. As assinaturas ficam mais simples, mas o erro só aparece se algum teste passar por ali.

### D11. Null em execução e `Modify` (item 1 da revisão de 2026-12-23)

**Decisão (2026-12-24)**:
- **Null continua sendo null em execução**, mesmo depois que o marcador virou `NotNull`. O `struct` guarda se há valor;
  os passos do `That` ignoram null (menos `NotNull` e `Filled`) e nunca veem `default(T)`.
- **O `Modify` só roda se não houve nenhum erro crítico do próprio valor antes dele**, em qualquer `That` (D12). Cancelado, encerra a
  cadeia.
- **O `Modify` recebe o null** numa cadeia `MaybeNull`. Se a transformação não o trata, a exceção sobe: é código do
  usuário.
- **Um `Modify` que devolve null não lança nem vira erro** (2026-12-29): o null segue na cadeia, e cabe ao dev testá-lo com
  `NotNull()`. Assim, `.Modify(x => x ?? value!).That(v => v.NotNull()).Modify(...)` pode ser escrito.
- **Numa cadeia cancelada, o lambda do `That` é chamado, mas as regras não são avaliadas** (2026-12-29): um argumento
  inválido lança sempre, com qualquer valor de entrada (D21).

Protótipo verificado no .NET 10, com sobrecargas de `Modify` em classes estáticas separadas por `class`/`struct`, sem
ambiguidade:

| Chamada | Saída |
|---|---|
| `string?` → `Modify(x => x ?? "p")` | `string?` (`CS8600` se atribuído a `string`; um `NotNull()` depois resolve) |
| `string?` → `Modify(x => x.Trim())` | warning `CS8602` |
| `int?` → `Modify(x => x ?? 18)` | `int` |
| `string?` → `NotNull` → `Modify(x => x.Trim())` | `string` |
| `string?` → `NotNull` → `Modify(x => Busca(x))`, que devolve `string?` | warnings `CS8621`/`CS8714` |

A saída de referência é sempre `MaybeNull` pelo mesmo motivo do D3: o C# não distingue `string` de `string?` por
sobrecarga.

**Alternativas descartadas**
- `Modify` ignorar o null: impede o valor padrão.
- Um crítico encerrar a cadeia inteira: mais simples, mas perde os erros dos `That` seguintes.
- Olhar só o `That` imediatamente anterior: o `Modify` rodaria sobre um valor já reprovado num `That` mais antigo.

### D12. Um crítico não sobe do filho para o pai (item 2 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: o `Member` é o "`That` de uma propriedade". Um crítico dentro dele (ou de um item de `Each`)
para só aquele ramo; o `That` pai, os `Modify` seguintes e a cadeia continuam. O cancelamento da cadeia, portanto, não
pode ser calculado com `Errors.Any(e => e.IsCritical)`: ele é um estado do próprio ramo.

Consequências:
- `o.Critical()` na raiz só reage a erros de regras da própria raiz. `Scope.Subtree` torna críticos os erros dos filhos,
  mas cada um continua parando só o seu ramo.
- Um `Modify` que lê um filho reprovado pode lançar exceção, que sobe. Para impedi-lo, a condição vai para o pai:
  `.Must(x => x.Entrega is not null, ...).Critical()`.

**Alternativa descartada**: qualquer erro crítico da árvore impedir o `Modify`. Protege mais, mas um filho interferiria
no ramo do pai.

### D13. Sem `Modify` dentro do `Member`

**Decisão (2026-12-24)**: na v1, o `Modify` só existe na cadeia, fora dos lambdas de regras. Assim ele sempre muda o
valor que sai. Dentro de um `Member`, ele mudaria só o valor visto pelas regras seguintes do ramo, e o objeto sairia
sem a transformação. Pode ser acrescentado depois sem quebrar ninguém.

### D14. O que um crítico interrompe (item 3 da revisão de 2026-12-23)

**Decisão (2026-12-24)**, definição única: um crítico para o resto do lambda **do valor em que ocorreu** e os `Modify`
seguintes desse valor.

| Onde | É outro valor? | O que o crítico para |
|---|---|---|
| `That` | não | o resto daquele `That` e os `Modify` seguintes; o próximo `That` roda, se não houver um `Modify` cancelado antes |
| `When` | não (é só um `if`) | o mesmo que pararia sem o `When` |
| `Member`, item de `Each` | sim | só o ramo do filho (D12) |

`o.Critical()` vale para todas as regras do valor em que foi declarado, inclusive as de dentro de um `When`; na raiz,
alcança todos os `That` e cancela a cadeia.

**Alternativa descartada**: o `When` como ramo próprio. Uma condição em volta da regra mudaria o significado do
`.Critical()` dela.

### D15. Erro cru: o caminho sobe do filho para o pai (item 4 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: o filho não conhece o pai.
1. A regra que falha cria um **erro cru** (tipo interno): código, valor, argumentos, `EnsureMessage` ou texto, gravidade
   e caminho **relativo** ao ramo. Nada é formatado.
2. Ao sair de um ramo com erros, o pai acrescenta o seu trecho ao caminho deles: `.Nome` → `[1].Nome` →
   `.Itens[1].Nome`.
3. `.Critical()`, `.WithMessage()` e `.At()` trocam o último erro cru. O `struct` guarda se a última regra falhou; se ela
   passou ou foi pulada, o modificador não faz nada.
4. No fim do `That`, cada erro cru vira `EnsureError`, com o caminho completo e a mensagem formatada.

As opções herdadas (`Critical`, `Sensitive`, `NoPath`, cultura) descem para o filho por valor; só o caminho, que tem
profundidade livre, sobe.

Protótipo medido no .NET 10 (Release, `GC.GetAllocatedBytesForCurrentThread()`, já aquecido), caminho válido:

| Cadeia | Alocação |
|---|---|
| `NotNull().MaxLength(100)` | 0 B |
| `MaxLength(5).WithMessage("texto").Critical()` | 0 B |
| `In(["SP", "RJ"])` com `params ReadOnlySpan<T>` | 0 B |
| `Must(...).At(...)`, sem contar a criação da mensagem | 0 B |
| `Member` → `Member` → `Each` (sobre `List<T>`) → `Member` | 0 B |
| `new LiteralMessage("x")` (simulado) | 24 B |

Não medidos: a herança das opções e o `Each` sobre outras coleções (o enumerador pode alocar; a spec aceita).

Cuidados na implementação:
- Uma lambda que captura parâmetros aloca a closure já na **entrada** do método, mesmo se o erro não acontece. O código
  de erro que captura fica num método separado.
- `In` recebe `ReadOnlySpan<T>`, para a expressão de coleção não alocar.

**Alternativas descartadas**
- `ref struct` com campo `ref` para o pai: não compila (`CS9050`, um campo `ref` não aponta para um `ref struct`).
- Contexto do pai numa classe: aloca a cada `Member`, mesmo no caminho válido.

### D16. Mensagem do `Must` só como `EnsureMessage` (itens 4 e 11 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: o `Must` recebe só `EnsureMessage`, sem sobrecarga de `string` nem conversão implícita. Um
açúcar sintático para reduzir a verbosidade será avaliado depois; acrescentá-lo não quebra ninguém.

Consequência: `new LiteralMessage(...)` ou `new LocalizedMessage(...)` dentro da chamada aloca também no caminho válido
(24 B no protótipo). É alocação do código do usuário, aceita na spec; quem precisa evitá-la guarda a mensagem num campo
`static readonly`.

**Alternativa descartada (por ora)**: sobrecarga `Must(predicado, code, string)`, como no `WithMessage(string)`.

### D17. Analisador para retorno descartado (item 5 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: como cada chamada devolve um `struct` novo (D6), descartar o retorno perde os erros em
silêncio. Um analisador Roslyn (`src/Ensurance.Analyzers`, `netstandard2.0`), distribuído **no mesmo pacote NuGet**, gera
o erro `ENS001`. Ele olha as instruções de expressão cujo tipo é da família `Ensuring`, `Rules` ou `EnsureResult<T>`;
por isso cobre também as regras do dev e os métodos dele que devolvem `EnsureResult<T>` (`Cpf.Create(x);`). Não é
dependência em execução. Ainda sem protótipo.

**Alternativas descartadas**
- Só documentar: um valor inválido passaria como válido, sem aviso.
- Coletor mutável compartilhado: contraria a regra F4 e aloca no caminho válido.

### D18. Isolamento do registro global nos testes (item 7 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: os testes que chamam `MessageCatalog.AddJson` ficam numa coleção do xUnit com
`DisableParallelization = true`, que não roda junto com as outras. No fim de cada teste, o registro volta ao que era:
como ele é imutável, basta guardar a referência e devolvê-la, por um membro `internal` visível só a `Ensurance.Tests`
(`InternalsVisibleTo`). A API pública continua sem `Reset`.

**Alternativas descartadas**
- Registro por contexto (`AsyncLocal`): põe na produção um mecanismo que só serve aos testes.
- Chaves e culturas próprias por teste: não serve para os cenários que trocam uma mensagem padrão.

### D19. Compatível com AOT e trimming (item 19 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: `src/Ensurance` declara `IsAotCompatible=true` desde a task 1.1. Isso liga os analisadores de
AOT e de trimming, e, com warnings como erro, código incompatível não compila. As tabelas de mensagens são lidas com
`JsonDocument`, não com o `JsonSerializer` por reflexão (avisos `IL2026`/`IL3050`).

Verificado no .NET 10 com `PublishAot` (peças isoladas, sem avisos, executadas em binário nativo): máscara de `[Flags]`
com `Enum.GetValues<T>`, `Enum.TryParse<T>`, `INumber<T>`, `Regex` com `NonBacktracking` e `JsonDocument`.

**Alternativas descartadas**
- Declarar só depois da v1: um uso de reflexão que entrasse antes obrigaria a reescrever.
- Publicar um binário nativo na suíte de testes: exige compilador C e deixa a suíte lenta; pode entrar num CI.

### D20. `Ensure()` num `T` genérico sem restrição (item 20 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: não suportado na v1. Todo tipo concreto funciona; a limitação só existe dentro de um método
genérico, onde `valor.Ensure()` sobre um `T` sem restrição não compila (`CS0452`). O dev acrescenta `where T : class` ou
`where T : struct` (duas versões, se precisar das duas). Pode ser acrescentado depois.

Verificado no .NET 10: uma quarta entrada sem restrição, em classe separada, torna ambíguas as chamadas com `int` e
`int?` (`CS0121`). Na mesma classe das outras três, com `[OverloadResolutionPriority(-1)]` e parâmetros opcionais
fictícios para diferenciar as assinaturas, compila e funciona.

**Alternativa descartada (por ora)**: essa quarta entrada. Os parâmetros fictícios aparecem na API pública, e o `Modify`
e o `GetOrThrow()` também precisariam de versões sem restrição (não testado).

### D21. Argumentos inválidos nas regras (item 10 da revisão de 2026-12-23)

**Decisão (2026-12-24)**: a regra confere os seus argumentos na entrada, antes de olhar o valor ou um crítico anterior, e
lança a exceção de argumento padrão do .NET. É o mesmo comportamento do `Must` (`message: null`) e do `Matches` (padrão
não suportado). Limite natural: se o lambda não executa (`Member` sobre pai null, `When` falso, `Each` vazio), nada é
conferido.

**`Member` (2026-12-30)**: o seletor e o lambda de regras seguem a mesma decisão. O `Member` lança
`ArgumentNullException` na entrada, antes de olhar o valor ou um crítico anterior. Sem isso, um lambda null passaria em
silêncio enquanto o pai fosse null. O limite natural vale também para o `Member` pulado depois de um crítico ou de um
`Modify` cancelado: o lambda dele não executa, então os argumentos das regras de dentro não são conferidos.

O `In` tem três sobrecargas: `ReadOnlySpan<T>` (para `In(["SP", "RJ"])` não alocar), `T[]` e `IEnumerable<T>`. Verificado
no .NET 10: sem a de `T[]`, um array null vira um span vazio e o erro passaria despercebido; com ela, o array
null chega como null, e a expressão de coleção continua escolhendo o span.

**`Each` (2026-12-30)**: vale o mesmo que no `Member`, inclusive com a coleção null ou vazia.

**`When` (2027-01-01)**: vale o mesmo para o predicado e o lambda de regras, inclusive com o predicado falso. A conferência
só compara as duas referências com null: não chama o predicado nem as regras, e não aloca.

**Alternativas descartadas**
- Conferir só quando a regra é avaliada: um campo opcional esconderia o erro até alguém preenchê-lo.
- Virar erro de validação: culparia o usuário final por um bug do código.

### D22. Itens restantes da revisão de 2026-12-23 (8, 9, 12 a 18 e 21 a 25)

**Decisão (2026-12-24)**, aprovada em bloco (requisitos nas specs):
- **8**: o placeholder é o nome do parâmetro da regra. Renomear um parâmetro, portanto, quebra o contrato.
- **9**: o código é o nome da regra, igual em string e coleção, com uma mensagem padrão que serve aos dois.
- **12**: `Combine(valor, regras)` herda a cultura da primeira cadeia; uma cadeia inteira mantém a dela.
- **13**: `EnsureMessage.GetTemplate(CultureInfo)`; `IMessageSource.TryGet` fica como estava; numa fonte própria, a busca
  para nas culturas pai.
- **14**: `Errors` é `IReadOnlyList<EnsureError>`; `ToDictionary()` estende `IEnumerable<EnsureError>`, com chaves ordinais.
- **15**: todo teste "não compila" confere o código exato do diagnóstico. O cenário que ainda não cita o código recebe-o
  na task que o implementa.
- **16**: casos de borda em `ensure-rules`. As regras de comparação sobre string são bloqueadas com
  `[Obsolete(error: true)]`, como a família `Count` (D2).
- **17**: o `.Critical()` da regra vence o `o.Critical(Scope.Disabled)`, por ser a decisão mais próxima.
- **18**: cultura invariante usa os textos `en-US` com formatação invariante.
- **21**: o `Path` continua sendo o texto do código. Renomear uma variável muda as chaves do `ToDictionary()`; quem expõe
  erros numa API usa `o.Name(...)`. Nomes automáticos (camelCase, sem a raiz) podem vir depois.
- **22**: a `EnsureException` sobrescreve `Message`, para não sair o sufixo `(Parameter '...')`. Verificado no .NET 10.
- **23**: o autor de uma regra a torna crítica com `r.Must(...).Critical()`. Passar argumentos para placeholders numa
  regra do dev fica para depois da v1.
- **24**: ver D1 (espaços do seletor).
- **Nomes**: o registro global se chama `MessageCatalog` (antes `EnsureMessages`, que diferia por uma letra do tipo
  `EnsureMessage`).
- **25**: só documentação: o `Sensitive` não alcança o texto de exceções do código do dev (`int.Parse("segredo")`).

### D23. Teste de mutação ao fim de cada seção

**Decisão (2026-12-24)**: o Stryker.NET roda numa task "(sem teste)" ao fim de cada seção com código. Os sobreviventes
relevantes ganham testes; os ignorados ficam listados com o motivo. Não há nota mínima, porque alguns mutantes não mudam
o comportamento. Se um teste novo revelar um defeito no código, a correção passa por um ciclo próprio, com uma task nova.

Verificado com o Stryker.NET 5.2 no protótipo do D15 (.NET 10, warnings como erro): cerca de 28 s para 105 mutantes, sem
quebrar um teste de zero alocação. Entre os sobreviventes, `Length <= max` → `Length < max`, que nenhum cenário cobria
(ver `ensure-rules`, Requirement: Limites de tamanho inclusivos).

Limite: não cobre bem o que é verificado na compilação (nullability, `Step.*`, `[Obsolete]`); isso fica com os testes de
compilação com Roslyn.

**Alternativas descartadas**
- Dentro de cada ciclo: os testes já estão congelados quando o código existe, e cada sobrevivente exigiria `descongelar`.
- Só no fim da v1: os problemas se acumulam.

### D24. Testes além dos cenários

**Decisão (2026-12-24)**: quatro práticas complementam os testes de cenário.
1. **Propriedade (CsCheck)**: cadeias aleatórias comparadas com um modelo ingênuo, escrito no projeto de testes sem reusar
   código da biblioteca. Entram na gravidade (2.1), nos ramos (3.2) e no formatador (5.2). Uma falha achada vira também um
   teste de exemplo, com o caso reduzido.
2. **Contrato das regras**: uma tabela com uma linha por regra embutida, e os mesmos testes para todas (ignora null, é
   pulada depois de um crítico, `Code`, mensagem nas quatro culturas). Um teste por reflexão falha se uma regra ficar fora
   da tabela. Criada na 5.3 e ampliada em cada task da seção 8.
3. **Referência externa**: `PrecisionScale` (sem ignorar zeros) comparado com a precisão e a escala do `SqlDecimal` (8.3).
4. **Pacote pronto** (seção 10): um projeto que consome o `.nupkg` e um arquivo com a API pública aprovada
   (PublicApiGenerator).

Verificado no .NET 10: num protótipo com três defeitos plantados (limite de `MaxLength`, `WithMessage` na regra errada,
`.Critical()` sem parar a cadeia), o CsCheck achou os três em menos de 100 ms cada; a versão correta passou em 100 mil casos,
em 130 ms. O PublicApiGenerator leu os tipos genéricos do protótipo.

**Alternativas descartadas**
- Meta de cobertura: o teste de mutação (D23) já mostra o código sem teste.
- Snapshots para tudo: é fácil aprovar uma mudança errada sem ler. Só a API pública usa arquivo aprovado.
- Mocks: a biblioteca quase não tem dependências para simular.

### D25. `Filled` crítico por natureza

**Decisão (2026-12-29)**: `Filled` é o `NotNull` das strings. Com null, `""` ou só espaços, registra um erro crítico e para
o ramo, porque quem usa só precisa saber que o valor não está preenchido. Substitui a decisão anterior (erro normal, com
o null trocado por `""`), e a troca do null sai do código. Um `Modify` depois do `Filled` nunca recebe um texto não
preenchido vindo dele (`Filled` + `int.Parse` sobre `"   "` não lança).

**Alternativa descartada**: manter o erro normal e escrever `.Filled().Critical()` para parar. Quem esquece o `.Critical()`
recebe erros redundantes ou uma exceção no `Modify`.

### D26. `Each` com seletor da coleção

**Decisão (2026-12-30)**: a assinatura é `Each(seletor, regras)`, com o seletor no mesmo formato do `Member`:

```csharp
.Each(x => x.Itens, i => i.Positive())                                  // input.Itens[n]
.Member(x => x.Itens, l => l.NotEmpty().Each(x => x, i => i.Positive())) // o valor atual já é a coleção: input.Itens[n]
```

O seletor é um `Func<T, IEnumerable<TItem>?>`. A forma sem ele, `Each(i => i.Positive())`, não compila sobre um
`IEnumerable<T>` qualquer: o C# não infere `TItem` a partir da restrição `where C : IEnumerable<TItem>` (`CS0411`). Com
o seletor, o item é inferido pelo tipo que ele devolve.

Verificado num protótipo no .NET 10, sem warnings: `List<int>`, `string[]`, `string?[]`, `List<int?>`, `Queue<int>`,
`string`, `Dictionary<,>.Values`, `List<List<int>>` com `Each` aninhado e um membro `List<string>?`.

- São três sobrecargas, como no `Member` (D10): item de referência, sempre `MaybeNull`; tipo-valor; e tipo-valor anulável.
- Quando o corpo do seletor é o próprio parâmetro (`x => x`), a coleção não acrescenta trecho ao `Path`, só o `[n]`. Vale
  só para o `Each`; o D1 não muda para o `Member`.
- A coleção é percorrida como `IEnumerable<TItem>`, então o enumerador pode alocar (a spec aceita). O 0 B do D15 foi
  medido sobre `List<T>` e não vale para esta assinatura.

**Alternativas descartadas**
- Tipo explícito no lambda (`Each((Rules<int, NotNull, Step.None> i) => ...)`): funciona, mas é verboso e expõe os marcadores.
- Uma sobrecarga por tipo de coleção: a lista nunca fica completa, e o receptor de item de referência gera warning de
  nullability (`CS8620`) em `List<string>` ou em `List<string?>`, conforme a anotação.

## Risks / Trade-offs

- [Seletor profundo contorna a proteção de null: `x => x.Entrega.Cep` com `Entrega = null` lança
  `NullReferenceException`] → é código do usuário, então sobe (regra geral). A documentação recomenda um `Member` por
  nível (`Member(x => x.Entrega, e => e.Member(y => y.Cep, ...))`), que tem a proteção de null.
- [Casts e expressões complexas geram paths feios (`((Pj)x).Cnpj`)] → caem na regra "corpo inteiro"; o dev usa
  `o.Name(...)` se for mostrar ao usuário.
- [D3: quem passa um `string` declarado não anulável recebe `string?` de volta sem `NotNull()`] → documentar com
  destaque; o warning do compilador aponta o lugar, e a correção é um `NotNull()` (que também protege em tempo de execução).
- [D3/D10: os parâmetros de tipo extras aparecem para quem escreve regras personalizadas (`Rules<string, N, L>`)] →
  exemplos na documentação e nos XML docs; quem só usa as regras nunca escreve o tipo (é inferido no lambda).
- [D10: a mensagem do `CS1929` cita os marcadores e não é óbvia] → seção da documentação dedicada a esse erro.
- [D10: `.Critical()` depois de uma regra composta vale só para a última regra interna] → documentar; o autor da regra
  pode devolver `Step.None` para bloquear os modificadores.
- [D5: o `NonBacktracking` não suporta lookaround nem backreference, e alguns padrões comuns usam isso] → a
  `NotSupportedException` aparece no primeiro teste que exercita a regra; a documentação mostra como passar um `Regex`
  próprio.
- [D5: o cache de `Regex` por padrão pode crescer se o dev montar padrões dinâmicos] → a documentação recomenda um
  `Regex` próprio nesses casos; o limite do cache fica para a implementação.
- [D6: `struct`s grandes copiados a cada regra da cadeia custam CPU] → manter os `struct`s pequenos (valor + referências);
  medir no benchmark e, se preciso, passar por `in`/`ref`.
- [D15: a mensagem é formatada no fim do `That`; um objeto mutável alterado entre a falha e o fim do `That` aparece já
  alterado no `{Value}`] → caso raro, aceito.
- [D6: o teste de alocação pode ficar instável por causa do JIT na primeira execução] → aquecer antes de medir.
- [Formatação do código muda o path] → a normalização remove os espaços em volta dos acessos a membro e os operadores de null; comentários dentro do
  seletor não são tratados (caso raro, aceito).
- [D1: todo `?` antes de `[` é tratado como operador de null, mas num ternário ele pode ser do próprio ternário
  (`x => x.Flag ? [x.Ids[0]] : x.Lista`), e o `Path` sai deformado] → aceito (2026-12-29): um ternário não aponta para um
  membro; o dev usa outro seletor ou `o.Name(...)`.
- [D1: um literal dentro do buraco de uma string interpolada não é reconhecido como literal, e os espaços em volta de um
  ponto nele somem do `Path` (`$"{x.N(" a . b ")}"` vira `$"{x.N(" a.b ")}"`)] → aceito (2026-12-30): caso raro, que só
  afeta o texto do `Path`; tratar os buracos complicaria o regex. O dev usa outro seletor ou `o.Name(...)`.
