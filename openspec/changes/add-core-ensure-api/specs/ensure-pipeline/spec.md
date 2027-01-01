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
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled()).Each(x => x.Itens, i => i.Positive()).Must(x => x.Total > 0, code: "Total", message: new LocalizedMessage("total")))`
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

### Requirement: Cada That é um ramo
Cada estágio `That` SHALL ser um ramo próprio. Um erro crítico de regra (`.Critical()` ou regra crítica por natureza,
como `NotNull` e `Filled`) MUST cancelar o restante daquele `That` e todos os `Modify` seguintes da cadeia; um `That` que venha
antes do próximo `Modify` MUST começar normalmente.

#### Scenario: Critical de regra encerra só o That
- **GIVEN** `codigo = "ab"` e `codigo.Ensure().That(x => x.Matches(@"\A\d+\z").Critical().MaxLength(1)).That(x => x.MinLength(5))`
- **WHEN** a validação roda
- **THEN** existem os erros `Ensure.Matches` (crítico) e `Ensure.MinLength`, nessa ordem
- **AND** o `MaxLength` não é avaliado

#### Scenario: NotNull em That separado
- **GIVEN** `string? nome = null` e `nome.Ensure().That(x => x.NotNull()).That(x => x.Filled())`
- **WHEN** a validação roda
- **THEN** existem os erros `Ensure.NotNull` e `Ensure.Filled`, ambos críticos, porque o segundo `That` é um novo ramo
- **AND** com `x.NotNull().Filled()` no mesmo `That`, existiria só o `Ensure.NotNull`

### Requirement: Crítico de um filho não sobe
Um erro crítico dentro de um `Member` ou de um item de `Each` MUST interromper só o ramo desse filho. Ele MUST NOT
cancelar o restante do `That` pai, os `Modify` seguintes nem a cadeia, mesmo com `o.Critical()` na raiz. O erro continua
no resultado, com `IsCritical = true`.

#### Scenario: Crítico no Member não impede o Modify do pai
- **GIVEN** `pedido.Ensure().That(p => p.NotNull().Member(x => x.Entrega, e => e.NotNull())).Modify(p => p.Total).That(t => t.Positive())` com `Entrega = null` e `Total = -1`
- **WHEN** a validação roda
- **THEN** o `Modify` é executado e existem os erros `Ensure.NotNull` (em `pedido.Entrega`) e `Ensure.Positive`, nessa ordem

#### Scenario: Modify que lê o filho reprovado
- **GIVEN** a mesma cadeia com `.Modify(p => p.Entrega!.Cep)` no lugar do `Modify` e `Entrega = null`
- **WHEN** a validação roda
- **THEN** a `NullReferenceException` sobe para quem chamou (código do usuário)

#### Scenario: Critical na raiz e erro num filho
- **GIVEN** `pedido.Ensure(o => o.Critical()).That(p => p.Member(x => x.Nome, n => n.Filled())).That(p => p.Must(x => x.Total > 0, code: "Total", message: new LocalizedMessage("total")))` com `Nome = ""` e `Total = 0`
- **WHEN** a validação roda
- **THEN** existem os erros `Ensure.Filled` (em `pedido.Nome`) e `Total`

### Requirement: Modify cancelado encerra a cadeia
Se um `Modify` foi cancelado por um erro crítico anterior, em qualquer `That` da cadeia, nenhum estágio seguinte MUST ser executado, porque não existe o valor
transformado para validar.

#### Scenario: Modify cancelado encerra a cadeia
- **GIVEN** `t = "abc"` e `t.Ensure().That(x => x.NotNull().Matches(@"\A\d+\z").Critical()).Modify(x => int.Parse(x)).That(x => x.Positive())`
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado, o `Positive` não é avaliado e existe só o erro `Ensure.Matches`

### Requirement: That depois de um Modify cancelado
Depois de um `Modify` cancelado, as regras de um `That` MUST NOT ser avaliadas nem gerar erro, mas o lambda desse `That`
MUST ser chamado, para que um argumento inválido numa regra sempre lance exceção (ver Requirement de ensure-rules:
Argumentos inválidos lançam exceção).

#### Scenario: Argumento inválido depois de um Modify cancelado
- **GIVEN** `string? t = null` e `t.Ensure().That(x => x.NotNull()).Modify(x => int.Parse(x)).That(x => x.InRange(10, 1))`
- **WHEN** a validação roda
- **THEN** a exceção de argumento do `InRange` sobe, embora o `Modify` não tenha sido executado

### Requirement: Critical na raiz cancela a cadeia
Com `o.Critical()` nas opções do `Ensure`, o primeiro erro de uma regra da própria raiz MUST cancelar a cadeia inteira (todos os `That` e `Modify`
seguintes). As cadeias de um `Combine` MUST ser independentes entre si.

#### Scenario: Critical de ramo cancela a cadeia
- **GIVEN** `codigo = "ab"` e `codigo.Ensure(o => o.Critical()).That(x => x.Matches(@"\A\d+\z")).That(x => x.MinLength(5))`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Matches`, crítico

### Requirement: Todo passo ignora null
Todo passo de um `That` (regras, `Member`, `Each`, `When`, `Must`) MUST ser ignorado quando o valor atual é null, exceto
`NotNull` e `Filled`. Nenhum seletor ou predicado do usuário MUST ser executado sobre um valor atual null. O
`Modify` não é um passo do `That` e recebe o null (ver Requirement: Modify recebe null).

#### Scenario: Member sobre pai null
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled()))` com `input = null`
- **WHEN** a validação roda
- **THEN** o seletor `x => x.Nome` não é executado e o resultado é válido

#### Scenario: Item null numa coleção
- **GIVEN** `itens = [item1, null]` e `.Each(x => x, i => i.Member(x => x.Preco, p => p.Positive()))`
- **WHEN** a validação roda
- **THEN** o item null é ignorado, sem `NullReferenceException`

### Requirement: Null em execução depois do NotNull
Para ignorar null, MUST valer o valor em execução, não o tipo: depois de um `NotNull` que falhou, o valor MUST continuar
sendo null nos próximos `That`, mesmo que o tipo já seja não anulável. Um tipo-valor null MUST NOT ser visto pelas regras
como `default(T)`.

#### Scenario: Tipo-valor null depois de um NotNull que falhou
- **GIVEN** `int? idade = null` e `idade.Ensure().That(x => x.NotNull()).That(x => x.Positive())`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.NotNull` (o `Positive` não é avaliado sobre 0)

### Requirement: Inferência de nullability
Quando `NotNull()` (ou `Filled()`, para string) aparece numa cadeia de regras, as regras seguintes e o valor que sai do
`That` MUST ser vistos pelo compilador como não anuláveis, sem warnings de nullability. Isso MUST valer para tipos de
referência e para tipos-valor anuláveis (`int?` → `int` só com `NotNull()`, sem `Modify`).

#### Scenario: Tipo inferido no That
- **WHEN** o dev escreve `string nome = entrada.Ensure().That(n => n.NotNull().MinLength(1)).GetOrThrow()` com `entrada` do tipo `string?`
- **THEN** o código compila sem warning de nullability

#### Scenario: Tipo-valor anulável sem Modify
- **WHEN** o dev escreve `int idade = idadeOpcional.Ensure().That(x => x.NotNull().InRange(0, 150)).GetOrThrow()` com `idadeOpcional` do tipo `int?`
- **THEN** o código compila sem warning e, com `idadeOpcional = 30`, o resultado é o `int` 30

#### Scenario: Tipo inferido no Member
- **WHEN** o dev escreve `.Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled()))` com `Entrega` do tipo `Endereco?`
- **THEN** o seletor `x => x.Cep` compila sem warning de nullability

### Requirement: Referência entra como anulável
Para tipos de referência, a entrada MUST ser tratada como "pode ser null", mesmo que o tipo declarado seja não anulável:
sem `NotNull()` ou `Filled()`, o valor que sai é anulável (`string` → `string?`). Para tipos-valor não anuláveis, a
saída MUST continuar não anulável.

#### Scenario: Referência sem NotNull sai anulável
- **WHEN** o dev escreve `string r = codigo.Ensure().That(x => x.MaxLength(3)).GetOrThrow()` com `codigo` do tipo `string`
- **THEN** o compilador emite um warning de nullability na atribuição (a saída é `string?`)

### Requirement: Predicados recebem o tipo não anulável
Os predicados e as regras (inclusive `Must` e as regras personalizadas) MUST receber sempre o valor com o tipo não
anulável, porque nenhum passo roda sobre null. Uma regra personalizada MUST poder ser declarada uma única vez e valer
antes e depois do `NotNull()`.

#### Scenario: Predicado recebe o tipo não anulável
- **WHEN** o dev escreve `entrada.Ensure().That(x => x.Must(v => v.Length > 0, code: "C", message: new LiteralMessage("m")))` com `entrada` do tipo `string?`
- **THEN** o lambda `v => v.Length > 0` compila sem warning de nullability (`v` é `string`)

#### Scenario: Regra personalizada escrita uma vez
- **GIVEN** uma regra personalizada declarada uma única vez para string
- **WHEN** ela é usada numa cadeia de `string?` antes do `NotNull()` e numa cadeia depois do `NotNull()`
- **THEN** as duas chamadas compilam sem warning, e a segunda mantém a saída não anulável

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

#### Scenario: Regra composta reaproveita a validação de um tipo
- **GIVEN** uma extensão do dev `Endereco<N, L>(this Rules<Endereco, N, L> r)` que aplica `Member(x => x.Cep, ...)` e `Member(x => x.Cidade, ...)`
- **AND** `.Member(x => x.Entrega, e => e.NotNull().Endereco()).Member(x => x.Cobranca, c => c.Endereco())` com `Cep` inválido nos dois
- **WHEN** a validação roda
- **THEN** existem erros em `input.Entrega.Cep` e `input.Cobranca.Cep`

### Requirement: Argumentos null no Member
Um seletor ou um lambda de regras null é erro de quem escreveu a validação: o `Member` MUST lançar
`ArgumentNullException` sempre que é chamado, mesmo que o valor atual seja null ou que um crítico anterior o fizesse ser
pulado.

#### Scenario: Seletor null com valor null
- **GIVEN** `Pedido? pedido = null` e `.Member(seletor!, n => n.Filled())`, com `seletor` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "selector"`, e não há erro de validação

#### Scenario: Regras null com valor null
- **GIVEN** `Pedido? pedido = null` e `.Member(x => x.Nome, regras!)`, com `regras` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "member"`, e não há erro de validação

#### Scenario: Seletor ou regras null depois de um crítico
- **GIVEN** `nome = ""` e um `Member` com o seletor ou as regras null depois de `n.Filled()`
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe

### Requirement: Caminho dos membros
O caminho de um `Member` MUST ser o caminho do pai + `"."` + o corpo do seletor sem o parâmetro do lambda. Se o corpo não
começa com o parâmetro, MUST ser usado o corpo inteiro. O caminho de um item de `Each` MUST ser o da coleção, montado do
mesmo jeito a partir do seletor, + `[n]`. Quando o seletor do `Each` devolve o próprio valor (`x => x`), o caminho da
coleção MUST ser o do valor atual, sem trecho novo.

#### Scenario: Membro simples
- **WHEN** a validação é `input.Ensure().That(x => x.Member(i => i.id, id => id.Positive()))` e falha
- **THEN** o erro tem `Path = "input.id"`

#### Scenario: Membro aninhado
- **WHEN** um erro ocorre em `.Member(x => x.Entrega, e => e.Member(y => y.Cep, ...))` sob `input`
- **THEN** o erro tem `Path = "input.Entrega.Cep"`

#### Scenario: Item de coleção
- **WHEN** o quarto item falha em `.Each(x => x.Itens, i => i.Member(x => x.Preco, p => p.Positive()))`
- **THEN** o erro tem `Path = "input.Itens[3].Preco"`

#### Scenario: Item do próprio valor
- **WHEN** o segundo item falha em `itens.Ensure().That(l => l.Each(x => x, i => i.Positive()))`
- **THEN** o erro tem `Path = "itens[1]"`
- **AND** com `.Member(x => x.Itens, l => l.Each(x => x, i => i.Positive()))` sob `input`, o erro tem `Path = "input.Itens[1]"`

### Requirement: Each
`Each(seletor, regras)` SHALL aplicar as regras a cada item da coleção devolvida pelo seletor, como um ramo independente
por item. Os erros de todos os itens MUST ser acumulados. Quando o valor atual já é a coleção, o seletor é `x => x`. Uma
coleção null MUST ser ignorada, como todo valor null.

#### Scenario: Vários itens inválidos
- **GIVEN** uma lista em que os itens 0 e 3 têm `Quantidade = 0`
- **WHEN** a validação roda com `.Each(x => x.Itens, i => i.Member(x => x.Quantidade, q => q.Positive()))`
- **THEN** existem erros em `input.Itens[0].Quantidade` e `input.Itens[3].Quantidade`

#### Scenario: Crítico num item não para os outros
- **GIVEN** `Itens = [null, "", "ab"]` e `.Each(x => x.Itens, i => i.NotNull().MinLength(3))`
- **WHEN** a validação roda
- **THEN** existem os erros `Ensure.NotNull` (em `input.Itens[0]`, crítico) e `Ensure.MinLength` (em `input.Itens[1]` e `input.Itens[2]`)

#### Scenario: Coleção null
- **GIVEN** `Itens = null` e `.Each(x => x.Itens, i => i.NotNull())`
- **WHEN** a validação roda
- **THEN** o resultado é válido, sem `NullReferenceException`

### Requirement: Argumentos null no Each
Como no `Member`, um seletor ou um lambda de regras null é erro de quem escreveu a validação: o `Each` MUST lançar
`ArgumentNullException` sempre que é chamado, mesmo que o valor atual seja null, que a coleção seja null ou vazia, ou que
um crítico anterior o fizesse ser pulado.

#### Scenario: Seletor null no Each com valor null
- **GIVEN** `Pedido? pedido = null` e `.Each(seletor!, i => i.Positive())`, com `seletor` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "selector"`, e não há erro de validação

#### Scenario: Regras null no Each com coleção vazia
- **GIVEN** uma coleção vazia e `.Each(x => x.Itens, regras!)`, com `regras` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "item"`, e não há erro de validação

#### Scenario: Seletor ou regras null no Each depois de um crítico
- **GIVEN** `nome = ""` e um `Each` com o seletor ou as regras null depois de `n.Filled()`
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe

### Requirement: Coleções aceitas pelo Each
`Each` MUST aceitar qualquer `IEnumerable<T>`, inclusive coleções sem índice (`HashSet<T>`) e sequências preguiçosas; o
índice `[n]` MUST ser a posição na ordem de enumeração. A biblioteca MAY enumerar a coleção mais de uma vez quando
outras regras de coleção a acompanham (ex.: `NotEmpty().Each(x => x, ...)`); isso é documentado.

#### Scenario: Coleção sem índice
- **GIVEN** um `HashSet<int>` com os itens `5` e `-1`, nessa ordem de enumeração, e `.Each(x => x, i => i.Positive())`
- **WHEN** a validação roda
- **THEN** existe um erro com o índice `[1]` no `Path`

### Requirement: Each sem opções
`Each` MUST NOT aceitar lambda de opções na v1: as opções vêm do `Member` que o contém (com `Scope.Subtree`).

#### Scenario: Each sem opções
- **WHEN** o dev escreve `.Each(x => x.Itens, i => i.Positive(), o => o.Critical())`
- **THEN** o código não compila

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

### Requirement: Argumentos null no When
Um predicado ou um lambda de regras null é erro de quem escreveu a validação: o `When` MUST lançar
`ArgumentNullException` sempre que é chamado, mesmo que o valor atual seja null, que um crítico anterior o fizesse ser
pulado ou que o predicado seja falso. A conferência MUST NOT executar o predicado nem as regras.

#### Scenario: Predicado null com valor null
- **GIVEN** `string? nome = null` e `.When(predicado!, n => n.Filled())`, com `predicado` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "predicate"`, e não há erro de validação

#### Scenario: Regras null com predicado falso
- **GIVEN** `nome = "Ana"` e `.When(_ => false, regras!)`, com `regras` null
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe com `ParamName = "then"`, e não há erro de validação

#### Scenario: Predicado ou regras null depois de um crítico
- **GIVEN** `nome = ""` e um `When` com o predicado ou as regras null depois de `n.Filled()`
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe

### Requirement: When não é um ramo
O `When` aplica regras ao mesmo valor e MUST se comportar como um `if`: um erro crítico dentro dele MUST ter o mesmo
efeito que teria sem o `When`, ou seja, cancelar o restante do `That` (ou do `Member`/item de `Each`) que o contém e, na
cadeia, os `Modify` seguintes.

#### Scenario: Crítico dentro do When para o That
- **GIVEN** `documento = "abc"` e `documento.Ensure().That(d => d.NotNull().When(_ => true, n => n.Matches(@"\A\d+\z").Critical()).MaxLength(2)).Modify(d => int.Parse(d))`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Matches`, crítico: o `MaxLength` não é avaliado e o `Modify` não é executado

#### Scenario: Crítico dentro do When num Member
- **GIVEN** `input.Ensure().That(p => p.Member(x => x.Doc, d => d.When(_ => true, n => n.Matches(@"\A\d+\z").Critical()).MaxLength(2)).Member(x => x.Nome, n => n.Filled()))` com `Doc = "abc"` e `Nome = ""`
- **WHEN** a validação roda
- **THEN** existem só os erros `Ensure.Matches` (em `input.Doc`) e `Ensure.Filled` (em `input.Nome`)

### Requirement: Must no objeto
`Must` aplicado ao objeto pai SHALL permitir validações entre campos. O erro MUST ter o caminho do objeto em que o `Must`
foi declarado.

#### Scenario: Regra entre campos
- **GIVEN** `periodo.Ensure().That(p => p.NotNull().Must(x => x.Fim > x.Inicio, code: "PeriodoInvalido", message: new LocalizedMessage("periodo.invalido")))` com `Fim < Inicio`
- **WHEN** a validação roda
- **THEN** existe o erro `PeriodoInvalido` com `Path = "periodo"`

### Requirement: At no Must
`.At(seletor)`, logo depois de um `Must`, SHALL ligar o erro desse `Must` a um membro do objeto: o `Path` do erro MUST
ser o caminho do objeto + `"."` + o seletor normalizado (as mesmas regras do caminho dos membros), e o `Name` MUST
copiar esse `Path`, salvo se o ramo tiver `o.Name(...)`. O seletor do `.At()` MUST NOT ser executado: só o texto dele é
usado. `.At()` MUST estar disponível somente logo depois de um `Must`.

#### Scenario: Erro ligado ao campo
- **GIVEN** `periodo.Ensure().That(p => p.NotNull().Must(x => x.Fim > x.Inicio, code: "Periodo.Ordem", message: new LiteralMessage("fim antes do início")).At(x => x.Fim))` com `Fim < Inicio`
- **WHEN** a validação roda
- **THEN** o erro tem `Path = "periodo.Fim"` e `Name = "periodo.Fim"`

#### Scenario: Seletor do At não executa
- **GIVEN** o mesmo `Must` com `.At(x => x.Entrega!.Cep)` e `Entrega = null`
- **WHEN** a validação falha
- **THEN** não há `NullReferenceException`, e o erro tem `Path = "periodo.Entrega.Cep"`

#### Scenario: At só depois de Must
- **WHEN** o dev escreve `x.MaxLength(3).At(y => y.Nome)`
- **THEN** o código não compila

### Requirement: Modify
`Modify(transformação)` SHALL ser um estágio fora do `That` que substitui o valor atual, podendo mudar o seu tipo. Ele
MUST ser executado se não houver nenhum erro crítico anterior do próprio valor, em qualquer `That` da cadeia; erros
normais e erros de filhos MUST NOT impedi-lo. Um `That`
depois de um `Modify` MUST validar o valor transformado, acumulando com os erros anteriores.

#### Scenario: Validar depois de transformar
- **GIVEN** `titulo = "   "` e `titulo.Ensure().That(t => t.NotNull()).Modify(t => t.Trim()).That(t => t.Filled())`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Filled`

#### Scenario: Transformação que muda o tipo
- **GIVEN** `string? texto = "30"` e `texto.Ensure().That(x => x.NotNull().Matches(@"\A\d+\z").Critical()).Modify(x => int.Parse(x)).That(x => x.InRange(0, 150)).GetOrThrow()`
- **WHEN** a validação roda
- **THEN** o resultado é o `int` 30

#### Scenario: Erro crítico impede o Modify
- **GIVEN** `string? texto = null` e a mesma cadeia
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado e existe só o erro `Ensure.NotNull`

#### Scenario: Crítico num That mais antigo impede o Modify
- **GIVEN** `string? texto = "abc"` e `texto.Ensure().That(x => x.NotNull().Matches(@"\A\d+\z").Critical()).That(x => x.MaxLength(9)).Modify(x => int.Parse(x))`
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado, não há `FormatException` e existe só o erro `Ensure.Matches`

#### Scenario: NotNull num That mais antigo impede o Modify
- **GIVEN** `string? nome = null` e `nome.Ensure().That(x => x.NotNull()).That(x => x.MinLength(1)).Modify(x => x.Trim())`
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado, não há `NullReferenceException` e existe só o erro `Ensure.NotNull`

### Requirement: Modify só fora do That
Na v1, o `Modify` MUST existir somente como estágio da cadeia: ele MUST NOT estar disponível dentro dos lambdas de
`That`, `Member`, `Each` e `When`.

#### Scenario: Modify dentro do Member
- **WHEN** o dev escreve `.Member(x => x.Cep, c => c.NotNull().Modify(v => v.Replace("-", "")))`
- **THEN** o código não compila (`CS0411`)

### Requirement: Modify recebe null
Numa cadeia que pode ser null, o `Modify` MUST ser executado também quando o valor é null, e a transformação MUST
receber o tipo anulável (`string?`, `int?`), para poder trocar o null por um valor padrão. Tratar o null é
responsabilidade do dev: uma exceção na transformação sobe (ver Requirement: Código do usuário sempre sobe). Numa cadeia
não anulável, a transformação MUST receber o tipo não anulável.

#### Scenario: Null vira valor padrão
- **GIVEN** `string? apelido = null` e `apelido.Ensure().Modify(a => a ?? "sem apelido").That(a => a.MaxLength(30)).ToResult()`
- **WHEN** a validação roda
- **THEN** o resultado é válido com o valor `"sem apelido"`

#### Scenario: Null continua null
- **GIVEN** `string? apelido = null` e `apelido.Ensure().That(a => a.MaxLength(30)).Modify(a => a?.Trim()).ToResult()`
- **WHEN** a validação roda
- **THEN** o resultado é válido com o valor null

#### Scenario: Compilador avisa quando o null não é tratado
- **WHEN** o dev escreve `apelido.Ensure().Modify(a => a.Trim())` com `apelido` do tipo `string?`
- **THEN** o compilador emite o warning `CS8602`

### Requirement: Modify que devolve null
Se a transformação devolve null, mesmo com o tipo de saída não anulável (por `!` ou por um warning ignorado), o `Modify`
MUST NOT lançar exceção nem registrar erro: o null segue na cadeia como valor atual. Testá-lo com `NotNull()` antes do
próximo `Modify` ou do fim da cadeia é responsabilidade do dev.

#### Scenario: Null devolvido pelo Modify é testado com NotNull
- **GIVEN** `entrada = "Ana"`, `string? outro = null` e `entrada.Ensure().That(v => v.NotNull()).Modify(v => outro!).That(v => v.NotNull()).Modify(v => v.Trim())`
- **WHEN** a validação roda
- **THEN** o primeiro `Modify` não lança exceção, o segundo não é executado e existe só o erro `Ensure.NotNull`, crítico

### Requirement: Nullability da saída do Modify
Numa cadeia que pode ser null, a saída do `Modify` MUST seguir a regra da entrada: tipo de referência sai anulável, e
tipo-valor sai conforme o tipo devolvido (`int` → não anulável, `int?` → anulável). Numa cadeia não anulável, a saída
MUST continuar não anulável.

#### Scenario: Tipo-valor com padrão sai não anulável
- **WHEN** o dev escreve `int r = idade.Ensure().Modify(x => x ?? 18).GetOrThrow()` com `int? idade = null`
- **THEN** o código compila sem warning e o resultado é 18

#### Scenario: Referência com padrão precisa de NotNull para sair não anulável
- **WHEN** o dev escreve `string r = apelido.Ensure().Modify(a => a ?? "x").That(a => a.NotNull()).GetOrThrow()` com `string? apelido = null`
- **THEN** o código compila sem warning e o resultado é `"x"`
- **AND** sem o `That(a => a.NotNull())`, o compilador emite o warning `CS8600` na atribuição

#### Scenario: Referência para tipo-valor sai não anulável
- **WHEN** o dev escreve `int r = apelido.Ensure().Modify(a => a?.Length ?? 0).GetOrThrow()` com `string? apelido = null`
- **THEN** o código compila sem warning e o resultado é 0

#### Scenario: Referência para tipo-valor anulável sai anulável
- **WHEN** o dev escreve `int? r = apelido.Ensure().Modify(a => a?.Length).That(t => t.Positive()).GetOrThrow()` com `string? apelido = null`
- **THEN** o código compila sem warning, o `Positive` não é avaliado sobre 0 e o resultado é null

#### Scenario: Tipo-valor anulável continua anulável
- **WHEN** o dev escreve `int? r = idade.Ensure().Modify(x => x + 1).That(x => x.Positive()).GetOrThrow()` com `int? idade = null`
- **THEN** o código compila sem warning, o `Positive` não é avaliado sobre 0 e o resultado é null

#### Scenario: Tipo-valor para referência sai anulável
- **WHEN** o dev escreve `string? r = idade.Ensure().Modify(x => x?.ToString()).That(t => t.MinLength(1)).GetOrThrow()` com `int? idade = null`
- **THEN** o código compila sem warning, o `MinLength` não é avaliado e o resultado é null

### Requirement: Zero alocação no caminho válido
Uma cadeia de `That` com regras embutidas, sem `Member`, `Each` nem `Combine`, terminada em `GetOrThrow()`, MUST NOT
alocar memória no heap quando o valor é válido. O `ToResult()` MAY alocar só o objeto de resultado (`Valid<T>`).

#### Scenario: Cadeia simples válida não aloca
- **GIVEN** `nome = "Ana"` e `nome.Ensure().That(n => n.NotNull().MaxLength(100)).GetOrThrow()`, já executado uma vez (aquecido)
- **WHEN** a chamada é medida com `GC.GetAllocatedBytesForCurrentThread()` antes e depois
- **THEN** a diferença é zero

### Requirement: Alocação só no erro
Com `Member` e `Each`, as únicas alocações permitidas no caminho válido MUST ser as do próprio código do usuário
(closures que capturam variáveis, o enumerador de um `IEnumerable`, um `new LiteralMessage(...)` na chamada). A lista de erros, o `Path` e a formatação das
mensagens MUST ser criados somente quando há erro.

#### Scenario: Erro aloca só quando acontece
- **GIVEN** a mesma cadeia com `nome = null` e `ToResult()`
- **WHEN** a validação roda
- **THEN** o resultado é inválido, com o `Path` e a mensagem montados (a alocação acontece só neste caminho)

### Requirement: Retorno descartado não compila
O pacote SHALL trazer um analisador que gera o erro de compilação `ENS001` quando o retorno de uma expressão do tipo
cadeia (`Ensuring`, inclusive depois de `Combine`), regras (`Rules`) ou resultado (`EnsureResult<T>`) é descartado. Um
descarte explícito (`_ = ...`) MUST ser aceito. O `GetOrThrow()` MUST NOT ser acusado.

#### Scenario: Regra descartada dentro do lambda
- **WHEN** o dev escreve `nome.Ensure().That(x => { x.MaxLength(3); return x.Filled(); })`
- **THEN** o analisador gera o erro `ENS001` em `x.MaxLength(3)`

#### Scenario: Cadeia descartada
- **WHEN** o dev escreve `var e = nome.Ensure(); e.That(x => x.Filled()); e.GetOrThrow();`
- **THEN** o analisador gera o erro `ENS001` só em `e.That(x => x.Filled())`

#### Scenario: Resultado descartado
- **WHEN** o dev escreve `nome.Ensure().That(x => x.Filled()).ToResult();` como instrução
- **THEN** o analisador gera o erro `ENS001`

#### Scenario: Descarte explícito
- **WHEN** o dev escreve `_ = nome.Ensure().That(x => x.Filled()).ToResult();`
- **THEN** o analisador não gera nenhum diagnóstico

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

#### Scenario: Critical explícito vence o Disabled
- **GIVEN** `.Member(x => x.Nome, n => n.MinLength(3).Critical().Matches(@"\A\d+\z"), o => o.Critical(Scope.Disabled))` com `Nome = "ab"`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.MinLength`, crítico (o `.Critical()` da regra é a decisão mais próxima)

#### Scenario: Critical desligado não rebaixa o NotNull
- **GIVEN** um pai com `o.Critical(Scope.Subtree)` e o filho `.Member(x => x.Nome, n => n.NotNull().MinLength(3), o => o.Critical(Scope.Disabled))` com `Nome = null`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.NotNull`, crítico (a gravidade do `NotNull` é fixa)

### Requirement: Modificadores só depois de regras
Os modificadores de regra (`.Critical()`, `.WithMessage(...)` e, depois de `Must`, `.At(...)`) SHALL estar disponíveis
somente logo depois de uma regra. Depois de `Member`, `Each` e `When`, eles MUST NOT compilar; as opções desses ramos
vão no lambda de opções.

#### Scenario: Critical depois de Member
- **WHEN** o dev escreve `.Member(x => x.Nome, n => n.Filled()).Critical()`
- **THEN** o código não compila (`CS1929`)

#### Scenario: WithMessage depois de Each
- **WHEN** o dev escreve `.Each(x => x.Itens, i => i.Positive()).WithMessage("x")`
- **THEN** o código não compila

### Requirement: Nome do ramo
`o.Name(nome)` SHALL substituir o nome do ramo pelo texto informado, sem prefixo do pai. O `Name` MUST NOT ser herdado:
filhos sem `Name` mantêm o caminho do código. Sem `Name`, o nome do erro MUST ser igual ao seu `Path`. O texto de
`o.Name(...)` MAY conter `{Index}`, que MUST ser trocado pelo índice do item do `Each` mais próximo (o mais interno, se
houver `Each` aninhados). Fora de um `Each`, `{Index}` MUST ficar literal.

#### Scenario: Index no Name dentro do Each
- **WHEN** o quarto item falha em `.Each(x => x.Itens, i => i.Member(x => x.Preco, p => p.Positive(), o => o.Name("itens[{Index}].preco")))`
- **THEN** o erro tem `Name = "itens[3].preco"` e `Path = "input.Itens[3].Preco"`

#### Scenario: Index fora do Each
- **WHEN** um erro ocorre num ramo com `o => o.Name("campo{Index}")`, fora de qualquer `Each`
- **THEN** o erro tem `Name = "campo{Index}"`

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
