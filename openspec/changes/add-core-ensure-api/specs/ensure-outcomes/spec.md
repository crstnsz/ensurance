# Spec Delta

## Purpose

Define como uma validação termina na Ensurance: lançar exceção (`GetOrThrow`) ou devolver um resultado (`ToResult`), o
tipo `EnsureResult<T>` e os seus casos `Valid<T>`/`Invalid<T>`, a combinação de vários valores (`Combine`), a conversão
dos erros para APIs (`ToDictionary`) e a integração com LINQ.

## ADDED Requirements

### Requirement: GetOrThrow
`GetOrThrow()` SHALL devolver o valor validado (já transformado pelos `Modify`) quando não há erros. Havendo erros, MUST
lançar `EnsureException`, derivada de `ArgumentException`, com **todos** os erros acumulados em `.Errors`.

A `Message` da `EnsureException` MUST ter uma linha `Path: mensagem` por erro, na ordem dos erros, e o `ParamName` MUST
ser o `Path` do primeiro erro. O sufixo `(Parameter '...')` do `ArgumentException` MUST NOT aparecer.

#### Scenario: Mensagem da exceção com vários erros
- **GIVEN** `{ Id = -1, Nome = "" }` validado com `Member(Id, Positive)` e `Member(Nome, Filled)` sob `input`
- **WHEN** `GetOrThrow()` lança a `EnsureException`
- **THEN** a `Message` tem uma linha começando com `"input.Id: "` e outra com `"input.Nome: "`, nessa ordem
- **AND** o `ParamName` é `"input.Id"`, e a `Message` não contém `"(Parameter"`

#### Scenario: Valor válido
- **GIVEN** `nome = " Ana "` e `nome.Ensure().That(n => n.Filled()).Modify(n => n.Trim()).GetOrThrow()`
- **WHEN** a chamada termina
- **THEN** o resultado é `"Ana"`

#### Scenario: Todos os erros na exceção
- **GIVEN** `{ Id = -1, Nome = "" }` validado com `Member(Id, Positive)` e `Member(Nome, Filled)`
- **WHEN** `GetOrThrow()` é chamado
- **THEN** é lançada uma `EnsureException` com dois erros em `.Errors`
- **AND** ela pode ser capturada como `ArgumentException`

### Requirement: GetOrThrow com exceção própria
`GetOrThrow(fabrica)` SHALL receber uma função dos erros para uma exceção e MUST lançar a exceção devolvida por ela.
Uma exceção lançada dentro da própria fábrica MUST subir (regra geral do código do usuário).

#### Scenario: Exceção de domínio
- **GIVEN** `.GetOrThrow(errs => new DominioException(errs))` com a validação falhando
- **WHEN** a chamada termina
- **THEN** é lançada uma `DominioException` com os erros

### Requirement: ToResult e o tipo de resultado
`ToResult()` SHALL devolver um `EnsureResult<T>`, que MUST ser `Valid<T>` ou `Invalid<T>`. Nenhum outro subtipo MUST
poder existir fora da biblioteca (construtor da base `private protected`). Um `Invalid<T>` MUST ter sempre pelo menos um
erro. Na v1, `Valid<T>` e `Invalid<T>` MUST ser criados somente pela biblioteca (construtores não públicos); `EnsureError`
MUST ter construtor público, para testes e adaptadores. O tipo de `Errors` MUST ser `IReadOnlyList<EnsureError>`.

#### Scenario: Invalid nunca vazio
- **WHEN** qualquer validação produz um `Invalid<T>`
- **THEN** `Errors` tem pelo menos um item

#### Scenario: Erro criado à mão
- **WHEN** o dev escreve `new EnsureError(name: "x", path: "x", message: "m", code: "C", isCritical: false)`
- **THEN** o código compila

#### Scenario: Invalid não é criado fora da biblioteca
- **WHEN** o dev escreve `new Invalid<int>(...)`
- **THEN** o código não compila

#### Scenario: Resultado válido
- **GIVEN** `idade = 30` e `idade.Ensure().That(i => i.InRange(0, 150)).ToResult()`
- **WHEN** o resultado é inspecionado
- **THEN** ele é um `Valid<int>` com `Value = 30`

#### Scenario: Resultado inválido
- **GIVEN** `idade = 200` e a mesma validação
- **WHEN** o resultado é inspecionado
- **THEN** ele é um `Invalid<int>` com o erro `Ensure.InRange` em `Errors`

### Requirement: Valor inacessível em resultado inválido
`Value` SHALL existir **somente** em `Valid<T>` e `Errors` **somente** em `Invalid<T>`; a base `EnsureResult<T>` MUST NOT
expor nenhum dos dois. A base SHALL expor `IsValid`, `GetOrThrow()` e `Match()`. O acesso ao valor MUST
exigir `is`/`switch` com o tipo, `Match`, `GetOrThrow`, `EnsureResult.Combine` (estático) ou LINQ.

#### Scenario: Value não compila na base
- **WHEN** o dev escreve `EnsureResult<int> r = ...; var v = r.Value;`
- **THEN** o código não compila (`CS1061`)

#### Scenario: Pattern matching com desconstrução
- **WHEN** o dev escreve `r switch { Valid<int>(var v) => ..., Invalid<int>(var e) => ..., _ => throw new UnreachableException() }`
- **THEN** o código compila, e `v` é o valor e `e` são os erros

#### Scenario: IsValid sem acesso ao valor
- **GIVEN** um `EnsureResult<int>` inválido
- **WHEN** o dev consulta `r.IsValid`
- **THEN** obtém `false`, sem acesso ao valor nem aos erros

### Requirement: Match
`Match(valido, invalido)` SHALL chamar exatamente uma das duas funções (com o valor ou com os erros) e devolver o
resultado dela. É o caminho exaustivo, sem o `_ =>` exigido pelo `switch`.

#### Scenario: Match numa API
- **GIVEN** `r.Match(p => Results.Ok(p), e => Results.ValidationProblem(e.ToDictionary()))` com `r` inválido
- **WHEN** a chamada termina
- **THEN** a resposta é um `ValidationProblem` e a função de sucesso não é chamada

### Requirement: Combine fluente
Uma cadeia SHALL aceitar `.Combine(valor, regras, opções?)` para validar outro valor como ramo independente. O nome do
valor combinado MUST vir de `[CallerArgumentExpression]`. Os erros de todos os valores MUST ser acumulados. O lambda de
opções MUST ser o último parâmetro e opcional. Uma sobrecarga MUST aceitar uma cadeia `Ensuring<T>` inteira.

#### Scenario: Vários argumentos, todos os erros
- **GIVEN** `nome = ""`, `idade = 200`, `email = "x"`
- **AND** `nome.Ensure().That(x => x.Filled()).Combine(idade, x => x.InRange(0, 150)).Combine(email, x => x.Email()).GetOrThrow()`
- **WHEN** a chamada termina
- **THEN** a `EnsureException` tem três erros, com `Path` `"nome"`, `"idade"` e `"email"`

#### Scenario: Combine com cadeia inteira
- **GIVEN** `.Combine(idade.Ensure().That(x => x.NotNull()).Modify(x => x * 2))` com `int? idade = 15`
- **WHEN** a cadeia é válida
- **THEN** o valor correspondente na tupla é o `int` 30

### Requirement: Cultura no Combine
Um valor combinado com `.Combine(valor, regras)` MUST usar a cultura da primeira cadeia. Uma cadeia inteira passada ao
`Combine` MUST manter a cultura dela.

#### Scenario: Valor combinado herda a cultura
- **GIVEN** `CurrentUICulture = pt-BR` e `nome.Ensure(o => o.Culture("en-US")).That(x => x.Filled()).Combine(email, x => x.Email())` com os dois inválidos
- **WHEN** os erros são obtidos
- **THEN** as duas mensagens estão em inglês

#### Scenario: Cada cadeia com a sua cultura
- **GIVEN** `CurrentUICulture = pt-BR`, `nome.Ensure().That(x => x.Filled()).Combine(email.Ensure(o => o.Culture("en-US")).That(x => x.Email()))` com os dois inválidos
- **WHEN** os erros são obtidos
- **THEN** a mensagem de `nome` está em português e a de `email` em inglês

### Requirement: Cadeia fechada depois do Combine
Depois de um `Combine`, a cadeia MUST aceitar apenas outro `Combine`, `GetOrThrow()` ou `ToResult()`. O valor de sucesso
MUST ser uma tupla com os valores na ordem em que foram combinados.

#### Scenario: Tupla de sucesso
- **WHEN** a mesma cadeia é válida
- **THEN** `var (n, i, e) = ...GetOrThrow()` devolve os três valores, na ordem

#### Scenario: Cadeia fecha depois do Combine
- **WHEN** o dev escreve `.Combine(idade, x => x.Positive()).That(...)`
- **THEN** o código não compila

### Requirement: Combine estático
`EnsureResult.Combine(r1, r2, ...)` SHALL juntar `EnsureResult` já prontos num único resultado: válido com a tupla dos
valores se todos forem válidos; senão, inválido com os erros de **todos** os inválidos.

#### Scenario: Value objects
- **GIVEN** `Cpf.Create("x")` e `Email.Create("y")`, ambos inválidos
- **WHEN** `EnsureResult.Combine(Cpf.Create("x"), Email.Create("y"))` é obtido
- **THEN** o resultado é inválido com os erros dos dois

### Requirement: Limite do Combine
O `Combine` (fluente e estático) SHALL aceitar no máximo **7 valores** numa mesma combinação, o tamanho de uma tupla sem
aninhamento. Um 8º valor MUST NOT compilar. Para mais valores, o dev combina resultados já combinados ou valida um
objeto com `Member`.

#### Scenario: Sete valores
- **WHEN** o dev encadeia um valor inicial e mais seis `Combine` e chama `GetOrThrow()`
- **THEN** o código compila e devolve uma tupla de 7 elementos

#### Scenario: Oitavo valor
- **WHEN** o dev acrescenta um sétimo `Combine` (8º valor) à mesma cadeia
- **THEN** o código não compila

### Requirement: ToDictionary
Uma sequência de erros (`IEnumerable<EnsureError>`) SHALL ter `ToDictionary()`, que devolve `IDictionary<string, string[]>` agrupando as mensagens por
`Name`, no formato aceito por `Results.ValidationProblem(...)`. Erros com `Name` vazio (por `NoPath` sem `Name`) MUST
ficar na chave `""`. As chaves MUST diferenciar maiúsculas de minúsculas (comparação ordinal).

#### Scenario: Chaves com maiúsculas diferentes
- **GIVEN** um erro com `Name = "cep"` e outro com `Name = "Cep"`
- **WHEN** `errors.ToDictionary()` é chamado
- **THEN** o dicionário tem duas chaves

#### Scenario: Agrupado por Name
- **GIVEN** dois erros em `input.Senha` e um em `entrega.cep` (via `o.Name`)
- **WHEN** `errors.ToDictionary()` é chamado
- **THEN** o dicionário tem as chaves `"input.Senha"` (duas mensagens) e `"entrega.cep"` (uma mensagem)

### Requirement: LINQ
O núcleo SHALL oferecer `Select` e `SelectMany` sobre `EnsureResult<T>`, para query syntax, com a semântica padrão do
LINQ: o primeiro resultado inválido interrompe a consulta e é devolvido. `Ensuring<T>` (a cadeia ainda em construção)
MUST NOT suportar query syntax.

#### Scenario: Dependência em sequência
- **GIVEN** `from c in Cpf.Create(a) from e in Email.Create(b) select new Cliente(c, e)` com o CPF inválido
- **WHEN** a consulta é avaliada
- **THEN** o resultado é inválido só com os erros do CPF, e `Email.Create` não é chamado

### Requirement: Fora do escopo dos resultados
Além de `Select`/`SelectMany` (para LINQ), o `EnsureResult<T>` MUST NOT oferecer `Map`, `Bind` ou outras operações de
biblioteca de Result, e a API MUST NOT ter
terminais ou regras assíncronas na v1.

#### Scenario: Sem terminais assíncronos
- **WHEN** os tipos públicos da biblioteca são inspecionados (reflexão)
- **THEN** nenhum método público devolve `Task`, `Task<T>`, `ValueTask` ou `ValueTask<T>` nem recebe um delegate que os devolva
