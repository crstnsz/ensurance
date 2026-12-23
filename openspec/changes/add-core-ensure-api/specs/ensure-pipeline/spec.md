# Spec Delta

## Purpose

Define como uma validação é montada e executada na Ensurance: a entrada `valor.Ensure()`, os estágios `That` e
`Modify`, os passos estruturais (`Member`, `Each`, `When`, `Must`), o tratamento de null, a gravidade, os nomes e caminhos
dos erros e as opções de ramo.

## ADDED Requirements

### Requirement: Entrada por extensão
Qualquer valor SHALL poder iniciar uma validação com o método de extensão `Ensure()`. O nome do valor MUST ser o texto
exato da expressão usada na chamada, capturado pelo compilador, sem `nameof` e sem embelezamento.

#### Scenario: Nome de variável
- **WHEN** o dev escreve `cliente.Ensure().That(c => c.NotNull())` com `cliente = null`
- **THEN** o erro tem `Path = "cliente"`

#### Scenario: Nome de expressão
- **WHEN** o dev escreve `(a + 1).Ensure().That(x => x.Positive())` com `a = -5`
- **THEN** o erro tem `Path = "a + 1"`

### Requirement: Estágio That
`That(regras)` SHALL aplicar as regras do lambda ao valor atual. Uma cadeia MUST aceitar vários `That`, e os erros de
todos os estágios MUST ser acumulados num único resultado.

#### Scenario: Vários erros normais acumulados
- **GIVEN** `nome = "a"` e `nome.Ensure().That(n => n.MinLength(3).Matches(@"\A\d+\z"))`
- **WHEN** o resultado é obtido com `ToResult()`
- **THEN** existem os erros `Ensure.MinLength` e `Ensure.Matches`

### Requirement: Ordem dos erros
Os erros MUST aparecer na ordem em que os passos foram declarados, percorrendo a árvore em profundidade: os erros de um
`Member`/`Each` entram no ponto em que o ramo foi declarado, e os itens de um `Each` seguem a ordem de enumeração. Entre
`Combine`s, os erros MUST seguir a ordem das cadeias. A ordem MUST ser determinística: a mesma entrada produz sempre a
mesma lista.

#### Scenario: Ordem de declaração com ramo no meio
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled()).Member(x => x.Itens, i => i.Each(it => it.Positive())).Must(x => x.Total > 0, code: "Total", message: new LocalizedMessage("total")))`
- **AND** `Nome = ""`, `Itens = [-1, 2, -3]` e `Total = 0`
- **WHEN** a validação roda
- **THEN** os erros, em ordem, estão em `input.Nome`, `input.Itens[0]`, `input.Itens[2]` e `input`

### Requirement: Gravidade e interrupção
Um erro crítico MUST interromper o ramo em que ocorreu: nenhum passo seguinte daquele ramo é executado, e os ramos
irmãos continuam. Um erro normal MUST ser registrado sem interromper nada. Qualquer regra normal MUST poder ser
promovida a crítica com `.Critical()` logo após ela.

#### Scenario: Crítico para o ramo, irmão continua
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled())).Member(x => x.Nome, n => n.Filled()))`
- **AND** `Entrega = null` e `Nome = ""`
- **WHEN** a validação roda
- **THEN** existem os erros `Ensure.NotNull` (em `input.Entrega`) e `Ensure.Filled` (em `input.Nome`)
- **AND** o `Cep` não é avaliado

#### Scenario: Critical na regra
- **GIVEN** `x.Matches(@"\A\d+\z").Critical().MaxLength(3)` com `"abcde"`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Matches`, crítico

### Requirement: Todo passo ignora null
Todo passo (regras, `Member`, `Each`, `When`, `Must`) MUST ser ignorado quando o valor atual é null, exceto `NotNull`
e `Filled`. Nenhum seletor ou predicado do usuário MUST ser executado sobre um valor atual null.

#### Scenario: Member sobre pai null
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled()))` com `input = null`
- **WHEN** a validação roda
- **THEN** o seletor `x => x.Nome` não é executado e o resultado é válido

#### Scenario: Item null numa coleção
- **GIVEN** `itens = [item1, null]` e `.Each(i => i.Member(x => x.Preco, p => p.Positive()))`
- **WHEN** a validação roda
- **THEN** o item null é ignorado, sem `NullReferenceException`

### Requirement: Inferência de nullability
Quando `NotNull()` (ou `Filled()`, para string) aparece numa cadeia de regras, as regras seguintes e o valor que sai do
`That` MUST ser vistos pelo compilador como não anuláveis, sem warnings de nullability.

#### Scenario: Tipo inferido no That
- **WHEN** o dev escreve `string nome = entrada.Ensure().That(n => n.NotNull().MinLength(1)).GetOrThrow()` com `entrada` do tipo `string?`
- **THEN** o código compila sem warning de nullability

#### Scenario: Tipo inferido no Member
- **WHEN** o dev escreve `.Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled()))` com `Entrega` do tipo `Endereco?`
- **THEN** o seletor `x => x.Cep` compila sem warning de nullability

### Requirement: Member
`Member(seletor, regras)` SHALL validar um membro do valor atual como um ramo independente. Os erros de membros irmãos
MUST ser acumulados. O mesmo membro MUST poder ser validado por mais de um `Member` (por exemplo, um crítico e outro
normal), e os erros dos dois compartilham o mesmo caminho.

#### Scenario: Membros irmãos acumulam
- **GIVEN** `{ Id = -1, Nome = "" }` e `.Member(x => x.Id, i => i.Positive()).Member(x => x.Nome, n => n.Filled())`
- **WHEN** a validação roda
- **THEN** existem dois erros: em `input.Id` e em `input.Nome`

#### Scenario: Mesmo membro duas vezes
- **GIVEN** `.Member(x => x.Senha, s => s.NotNull(), o => o.Critical()).Member(x => x.Senha, s => s.MinLength(8))` com `Senha = "abc"`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.MinLength` com `Path = "input.Senha"`

### Requirement: Caminho dos membros
O caminho de um `Member` MUST ser o caminho do pai + `"."` + o corpo do seletor sem o parâmetro do lambda. Se o corpo não
começa com o parâmetro, MUST ser usado o corpo inteiro. Nos itens de `Each`, o índice MUST ser acrescentado como `[n]`.

#### Scenario: Membro simples
- **WHEN** a validação é `input.Ensure().That(x => x.Member(i => i.id, id => id.Positive()))` e falha
- **THEN** o erro tem `Path = "input.id"`

#### Scenario: Membro aninhado
- **WHEN** um erro ocorre em `.Member(x => x.Entrega, e => e.Member(y => y.Cep, ...))` sob `input`
- **THEN** o erro tem `Path = "input.Entrega.Cep"`

#### Scenario: Item de coleção
- **WHEN** o quarto item falha em `.Member(x => x.Itens, i => i.Each(it => it.Member(x => x.Preco, p => p.Positive())))`
- **THEN** o erro tem `Path = "input.Itens[3].Preco"`

### Requirement: Each
`Each(regras)` SHALL aplicar as regras a cada item de uma coleção, como um ramo independente por item. Os erros de todos
os itens MUST ser acumulados.

#### Scenario: Vários itens inválidos
- **GIVEN** uma lista em que os itens 0 e 3 têm `Quantidade = 0`
- **WHEN** a validação roda com `.Each(i => i.Member(x => x.Quantidade, q => q.Positive()))`
- **THEN** existem erros em `input.Itens[0].Quantidade` e `input.Itens[3].Quantidade`

### Requirement: When
`When(predicado, regras)` SHALL aplicar as regras ao valor atual somente quando o predicado é verdadeiro. O predicado
MUST ser avaliado mesmo que outros ramos tenham falhado; a biblioteca MUST NOT criar proteção extra para o que o
predicado lê.

#### Scenario: Regra condicional
- **GIVEN** `Tipo = Juridica` e `.When(x => x.Tipo == TipoPessoa.Juridica, pj => pj.Member(x => x.Cnpj, c => c.Filled()))` com `Cnpj = ""`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Filled` em `input.Cnpj`

#### Scenario: Predicado falso
- **GIVEN** `Tipo = Fisica` e o mesmo `When`
- **WHEN** a validação roda
- **THEN** nenhuma regra de `Cnpj` é avaliada

### Requirement: Must no objeto
`Must` aplicado ao objeto pai SHALL permitir validações entre campos. O erro MUST ter o caminho do objeto em que o `Must`
foi declarado.

#### Scenario: Regra entre campos
- **GIVEN** `periodo.Ensure().That(p => p.NotNull().Must(x => x.Fim > x.Inicio, code: "PeriodoInvalido", message: new LocalizedMessage("periodo.invalido")))` com `Fim < Inicio`
- **WHEN** a validação roda
- **THEN** existe o erro `PeriodoInvalido` com `Path = "periodo"`

### Requirement: Modify
`Modify(transformação)` SHALL ser um estágio fora do `That` que substitui o valor atual, podendo mudar o seu tipo. Ele
MUST ser executado se não houver erro crítico até ali; erros normais MUST NOT impedi-lo. Um `That` depois de um `Modify`
MUST validar o valor transformado, acumulando com os erros anteriores.

#### Scenario: Validar depois de transformar
- **GIVEN** `titulo = "   "` e `titulo.Ensure().That(t => t.NotNull()).Modify(t => t.Trim()).That(t => t.Filled())`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Filled`

#### Scenario: Anulável para não anulável
- **GIVEN** `int? idade = 30` e `idade.Ensure().That(x => x.NotNull()).Modify(x => x.GetValueOrDefault()).That(x => x.InRange(0, 150)).GetOrThrow()`
- **WHEN** a validação roda
- **THEN** o resultado é o `int` 30

#### Scenario: Erro crítico impede o Modify
- **GIVEN** `int? idade = null` e a mesma cadeia
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado e existe só o erro `Ensure.NotNull`

### Requirement: Código do usuário sempre sobe
Uma exceção lançada por qualquer delegate do usuário (seletor de `Member`, predicado de `When` ou `Must`, transformação
de `Modify`, regras personalizadas) MUST propagar para quem chamou e MUST NOT ser convertida em erro de validação.

#### Scenario: Exceção no Modify
- **GIVEN** `.That(t => t.NotNull()).Modify(t => int.Parse(t))` com `"abc"`
- **WHEN** a validação roda
- **THEN** a `FormatException` sobe para quem chamou

#### Scenario: Exceção no predicado do When
- **GIVEN** `.When(x => x.Entrega.Pais == "BR", ...)` com `Entrega = null`
- **WHEN** a validação roda
- **THEN** a `NullReferenceException` sobe para quem chamou

### Requirement: Opções de ramo
`Ensure` e `Member` SHALL aceitar um lambda de opções que configura o ramo (`o => o.Sensitive(...).NoPath(...).Critical().Name(...)`).
No `Member`, o lambda de opções MUST ser o último parâmetro e opcional. `o.Critical()` MUST tornar críticas todas as
regras do ramo.

#### Scenario: Ramo crítico
- **GIVEN** `.Member(x => x.Senha, s => s.MinLength(8).Matches(forte), o => o.Critical())` com `"abc"`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.MinLength`, crítico, e o ramo para

### Requirement: Escopo das opções
As opções `Sensitive`, `NoPath` e `Critical` SHALL receber um escopo: `Scope.Branch` (só este ramo), `Scope.Subtree` (o
ramo e todos os descendentes) ou `Scope.Disabled` (desliga). Em `Sensitive` e `NoPath`, o escopo MUST ser obrigatório; em
`Critical`, o padrão MUST ser `Scope.Branch`. Vale a decisão mais próxima, para baixo.

#### Scenario: Herança com Subtree
- **GIVEN** `Cartao` com `o => o.Sensitive(Scope.Subtree)` e o filho `Numero` sem opções
- **AND** `Numero` com a regra `.MinLength(16).WithMessage("{Value} inválido")` e o valor `"1234"`
- **WHEN** a regra falha
- **THEN** a mensagem é `"*** inválido"`

#### Scenario: Disabled vale para baixo
- **GIVEN** `Cartao` com `Sensitive(Scope.Subtree)`, o filho `Bandeira` com `Sensitive(Scope.Disabled)` e o neto `Bandeira.Codigo` sem opções
- **AND** `Codigo` com a regra `.Length(3).WithMessage("{Value} inválido")` e o valor `"VI"`
- **WHEN** a regra falha
- **THEN** a mensagem é `"VI inválido"`

#### Scenario: Escopo obrigatório
- **WHEN** o dev escreve `o => o.Sensitive()` sem escopo
- **THEN** o código não compila

### Requirement: Nome do ramo
`o.Name(nome)` SHALL substituir o nome do ramo pelo texto informado, sem prefixo do pai. O `Name` MUST NOT ser herdado:
filhos sem `Name` mantêm o caminho do código. Sem `Name`, o nome do erro MUST ser igual ao seu `Path`.

#### Scenario: Name substitui o caminho inteiro
- **WHEN** um erro ocorre em `.Member(x => x.Cep, c => c.Filled(), o => o.Name("cep"))` dentro de `input.Entrega`
- **THEN** o erro tem `Name = "cep"` e `Path = "input.Entrega.Cep"`

#### Scenario: Name não é herdado
- **WHEN** um erro ocorre em `Cep`, filho de `.Member(x => x.Entrega, ..., o => o.Name("entrega"))`, sem `Name` próprio
- **THEN** o erro tem `Name = "input.Entrega.Cep"`

### Requirement: NoPath
`o.NoPath(escopo)` SHALL esvaziar o `Path` dos erros do ramo. Sem `Name` explícito, o `Name` MUST também ficar vazio,
porque ele copia o `Path` depois do `NoPath`.

#### Scenario: NoPath sem Name
- **WHEN** um erro ocorre num ramo com `o => o.NoPath(Scope.Branch)`
- **THEN** o erro tem `Path = ""` e `Name = ""`

#### Scenario: NoPath com Name
- **WHEN** um erro ocorre num ramo com `o => o.NoPath(Scope.Branch).Name("cartao")`
- **THEN** o erro tem `Path = ""` e `Name = "cartao"`

### Requirement: Cultura da árvore
`o.Culture(cultura)` SHALL existir somente nas opções de `Ensure` (raiz) e MUST valer para toda a árvore daquela
validação. Sem essa opção, a cultura MUST ser a `CurrentUICulture`.

#### Scenario: Cultura forçada
- **GIVEN** `CurrentUICulture = pt-BR` e `nome.Ensure(o => o.Culture("en-US")).That(n => n.Filled())` com `""`
- **WHEN** a validação roda
- **THEN** a mensagem do erro está em inglês

#### Scenario: Culture indisponível no Member
- **WHEN** o dev tenta usar `o.Culture(...)` nas opções de um `Member`
- **THEN** o código não compila
