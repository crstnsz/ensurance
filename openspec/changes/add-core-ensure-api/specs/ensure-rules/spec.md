# Spec Delta

## Purpose

Define o catálogo de regras embutidas que podem ser usadas dentro de `That(x => ...)` na v1 da Ensurance, cobrindo as
validações do Dawn.Guard e do FluentValidation, e o comportamento comum a todas as regras (null, gravidade, código e
mensagem padrão).

## ADDED Requirements

### Requirement: Comportamento comum das regras
Toda regra embutida SHALL ser um método encadeável sobre as regras do valor atual e SHALL devolver a cadeia para
permitir a próxima regra. Ao falhar, a regra MUST produzir um erro com o código `Ensure.<NomeDaRegra>` e com a mensagem
padrão da cultura vigente. Os argumentos da regra MUST estar disponíveis como placeholders (`{Max}`, `{Min}`...).

#### Scenario: Encadeamento e código do erro
- **GIVEN** `nome.Ensure().That(n => n.MinLength(3).MaxLength(10))` com `nome = "ab"`
- **WHEN** o resultado é obtido com `ToResult()`
- **THEN** existe um erro com `Code = "Ensure.MinLength"`
- **AND** a mensagem padrão em pt-BR é formatada com `{Min} = 3`

#### Scenario: Argumento da regra como placeholder
- **GIVEN** `.MaxLength(30).WithMessage("{Name} aceita no máximo {Max} caracteres")` sobre um valor com 31 caracteres
- **WHEN** a regra falha
- **THEN** a mensagem contém "no máximo 30 caracteres"

### Requirement: Nome dos placeholders das regras
O placeholder de um argumento MUST ser o nome do parâmetro da regra com a inicial maiúscula (`expected` → `{Expected}`).
Comparadores, `StringComparison` e opções booleanas não viram placeholder. Os nomes são contrato público: `min`, `max`,
`limit` (`GreaterThan`, `LessThan`), `length`, `count`, `expected`, `unexpected`, `prefix`, `suffix`, `pattern`,
`values`, `precision`, `scale`, `flag` e `scheme`.

#### Scenario: Placeholder do Equal
- **GIVEN** `s = "a"` e `x.Equal("b").WithMessage("esperado {Expected}")`
- **WHEN** a regra falha
- **THEN** a mensagem é `"esperado b"`

#### Scenario: Placeholder do In
- **GIVEN** `uf = "XX"` e `x.In(["SP", "RJ"]).WithMessage("use {Values}")`
- **WHEN** a regra falha
- **THEN** a mensagem é `"use SP, RJ"`

### Requirement: Um código por nome de regra
O código MUST depender só do nome da regra: `Empty`, `NotEmpty`, `Contains` e `DoesNotContain` têm o mesmo código em
string e em coleção, e a mensagem padrão MUST servir aos dois casos.

#### Scenario: Mesmo código em string e coleção
- **GIVEN** `nome = ""` e `itens = []`, cada um com `x.NotEmpty()`
- **WHEN** as duas validações rodam
- **THEN** os dois erros têm `Code = "Ensure.NotEmpty"`

### Requirement: Regras ignoram null
Toda regra embutida, exceto `NotNull` e `Filled`, MUST ser ignorada (considerada aprovada) quando o valor atual é null. Isso vale
também para os tipos-valor anuláveis (`int?`, `bool?`, `DateTime?`, enums anuláveis).

#### Scenario: Campo opcional
- **GIVEN** `apelido.Ensure().That(a => a.MinLength(3).Matches(@"\A[a-z]+\z"))` com `apelido = null`
- **WHEN** o resultado é obtido
- **THEN** o resultado é válido, sem erros

#### Scenario: Tipo-valor anulável
- **GIVEN** `int? idade = null` e `idade.Ensure().That(i => i.Positive())`
- **WHEN** o resultado é obtido
- **THEN** o resultado é válido

### Requirement: Argumentos inválidos lançam exceção
Um argumento inválido numa regra (tamanho negativo, mínimo maior que o máximo, escala maior que a precisão, argumento
obrigatório null) é erro de quem escreveu a regra: ela MUST lançar a exceção de argumento padrão do .NET sempre que é
chamada, mesmo que o valor seja null ou que um crítico anterior a fizesse ser pulada. Ele MUST NOT virar erro de
validação.

#### Scenario: Argumento inválido com valor null
- **GIVEN** `string? apelido = null` e `apelido.Ensure().That(a => a.MinLength(-1))`
- **WHEN** a validação roda
- **THEN** uma `ArgumentOutOfRangeException` sobe, e não há erro de validação

#### Scenario: Argumento inválido depois de um crítico
- **GIVEN** `string? nome = null` e `nome.Ensure().That(n => n.NotNull().MaxLength(-1))`
- **WHEN** a validação roda
- **THEN** uma `ArgumentOutOfRangeException` sobe

#### Scenario: Lista null no In
- **GIVEN** `string[]? ufs = null`, `uf = "SP"` e `x.In(ufs!)`
- **WHEN** a validação roda
- **THEN** uma `ArgumentNullException` sobe (o array null não é tratado como lista vazia)

#### Scenario: Intervalo invertido
- **GIVEN** `idade = 5` e `x.InRange(10, 1)`
- **WHEN** a validação roda
- **THEN** uma `ArgumentException` sobe, e não existe o erro `Ensure.InRange`

#### Scenario: Escala maior que a precisão
- **GIVEN** `valor = 1m` e `x.PrecisionScale(4, 5)`
- **WHEN** a validação roda
- **THEN** uma `ArgumentException` sobe

### Requirement: Gravidade das regras
`NotNull` e `Filled` SHALL ser as únicas regras embutidas críticas por natureza; a sua gravidade MUST NOT ser rebaixada.
Todas as demais regras embutidas SHALL ser normais por padrão e MUST poder ser marcadas como críticas na chamada com `.Critical()`.

#### Scenario: NotNull para a cadeia
- **GIVEN** `x.NotNull().MinLength(3)` com o valor null
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.NotNull`, marcado como crítico

#### Scenario: Regra normal promovida a crítica
- **GIVEN** `t.NotNull().Matches(@"\A\d+\z").Critical()` com o valor `"abc"`, seguido de `.Modify(t => int.Parse(t))`
- **WHEN** a validação roda
- **THEN** o erro `Ensure.Matches` é crítico e o `Modify` não é executado

### Requirement: Regras de null
O catálogo SHALL incluir `NotNull()` (falha se o valor é null; torna o tipo não anulável para as regras seguintes e para
a saída, tanto em tipos de referência quanto em tipos-valor anuláveis) e `Null()` (falha se o valor não é null).

#### Scenario: NotNull com string
- **GIVEN** `string? s = null` e `s.Ensure().That(x => x.NotNull())`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.NotNull`

#### Scenario: NotNull muda o tipo
- **GIVEN** `string? s = "a"` e `string r = s.Ensure().That(x => x.NotNull().MinLength(1)).GetOrThrow()`
- **WHEN** o código é compilado com nullability habilitada
- **THEN** a atribuição a `string` não gera warning de nullability

#### Scenario: Null exige ausência
- **GIVEN** `s = "a"` e `s.Ensure().That(x => x.Null())`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Null`

### Requirement: Regras de igualdade
O catálogo SHALL incluir `Equal(valor)`, `NotEqual(valor)` (ambas com sobrecarga de `IEqualityComparer<T>`; para string,
também com `StringComparison`), `Default()` e `NotDefault()` (para tipos-valor). A comparação de string padrão MUST ser
ordinal.

#### Scenario: Equal com comparação ordinal
- **GIVEN** `s = "abc"` e `x.Equal("ABC")`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Equal`

#### Scenario: Equal ignorando maiúsculas
- **GIVEN** `s = "abc"` e `x.Equal("ABC", StringComparison.OrdinalIgnoreCase)`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: NotDefault em Guid
- **GIVEN** `Guid id = Guid.Empty` e `id.Ensure().That(x => x.NotDefault())`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.NotDefault`

### Requirement: Regras de comparação
Para valores `IComparable<T>`, o catálogo SHALL incluir `Min(v)` (>= v), `Max(v)` (<= v), `GreaterThan(v)`,
`LessThan(v)`, `InRange(min, max)` (inclusivo) e `InRangeExclusive(min, max)`. Para números (todo tipo que
implementa `INumber<T>`, e os seus anuláveis), SHALL incluir também `Zero()`, `NotZero()`, `Positive()`, `NotPositive()`,
`Negative()` e `NotNegative()`.

#### Scenario: InRange inclusivo
- **GIVEN** `idade = 150` e `x.InRange(0, 150)`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: InRangeExclusive
- **GIVEN** `idade = 150` e `x.InRangeExclusive(0, 150)`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.InRangeExclusive` com `{Min} = 0` e `{Max} = 150` disponíveis na mensagem

#### Scenario: Positive em decimal
- **GIVEN** `preco = 0m` e `x.Positive()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Positive`

#### Scenario: Comparação com datas
- **GIVEN** `data = 2026-01-01` e `x.Min(new DateOnly(2026, 6, 1))`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Min`, com a data formatada na cultura da mensagem

### Requirement: Comparação não se aplica a string
Sobre `string`, as regras de comparação (`Min`, `Max`, `GreaterThan`, `LessThan`, `InRange`, `InRangeExclusive`) MUST NOT
compilar, com um erro que indica a regra equivalente da família `Length`: a ordem de textos depende da cultura.

#### Scenario: InRange em string bloqueado
- **WHEN** o dev escreve `nome.Ensure().That(x => x.InRange("a", "f"))` com `nome` do tipo `string`
- **THEN** o código não compila (`CS0619`)

### Requirement: Regra de precisão decimal
O catálogo SHALL incluir `PrecisionScale(precision, scale, ignoreTrailingZeros)` para `decimal`, falhando quando o
valor tem mais dígitos no total do que `precision` ou mais casas decimais do que `scale`. A contagem MUST ser a do SQL
Server: o zero antes da vírgula não conta, e os zeros depois dela contam (`0.001m` tem precisão 3 e escala 3).

#### Scenario: Zeros depois da vírgula contam
- **GIVEN** `valor = 0.001m` e `x.PrecisionScale(2, 3, ignoreTrailingZeros: false)`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.PrecisionScale`

#### Scenario: Casas decimais demais
- **GIVEN** `valor = 12.345m` e `x.PrecisionScale(4, 2, ignoreTrailingZeros: false)`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.PrecisionScale`

#### Scenario: Zeros à direita ignorados
- **GIVEN** `valor = 12.300m` e `x.PrecisionScale(4, 2, ignoreTrailingZeros: true)`
- **WHEN** a validação roda
- **THEN** o resultado é válido

### Requirement: Regras booleanas
O catálogo SHALL incluir `True()` e `False()` para `bool` e `bool?`.

#### Scenario: Aceite de termos
- **GIVEN** `aceitouTermos = false` e `x.True()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.True`

### Requirement: Regra Filled
O catálogo SHALL incluir `Filled()` para string: é o `NotNull` das strings, equivalente a
`!string.IsNullOrWhiteSpace(valor)`, e é a segunda exceção à regra do null. Com null, `""` ou só espaços, `Filled()` MUST
falhar com um único erro **crítico**, porque basta saber que o valor não está preenchido. O valor MUST NOT ser
substituído. O restante da cadeia enxerga o tipo como não anulável (`string?` → `string`).

#### Scenario: Filled com null
- **GIVEN** `string? nome = null` e `nome.Ensure().That(n => n.Filled())`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Filled`, crítico

#### Scenario: Filled sobre null seguido de outra regra
- **GIVEN** `string? nome = null` e `x.Filled().MinLength(3)`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Filled`, crítico

#### Scenario: Filled com vazio seguido de outra regra
- **GIVEN** `nome = ""` e `x.Filled().MinLength(3)`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Filled`, crítico

#### Scenario: Filled com espaços
- **GIVEN** `nome = "   "` e `x.Filled()`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.Filled`, crítico

#### Scenario: Filled reprovado impede o Modify
- **GIVEN** `quantidade = "   "` e `quantidade.Ensure().That(q => q.Filled()).Modify(q => int.Parse(q)).ToResult()`
- **WHEN** a validação roda
- **THEN** o `Modify` não é executado, não há `FormatException` e existe só o erro `Ensure.Filled`

#### Scenario: Parar no null com NotNull
- **GIVEN** `string? nome = null` e `x.NotNull().Filled().MinLength(3)`
- **WHEN** a validação roda
- **THEN** existe só o erro `Ensure.NotNull`, crítico

#### Scenario: Filled muda o tipo
- **GIVEN** `string? entrada = "Ana"` e `string nome = entrada.Ensure().That(n => n.Filled()).Modify(n => n.Trim()).GetOrThrow()`
- **WHEN** o código é compilado com nullability habilitada
- **THEN** não há warning de nullability no `Modify` nem na atribuição

### Requirement: Regras de string: conteúdo e tamanho
O catálogo SHALL incluir `Empty()`, `NotEmpty()`, `WhiteSpace()`, `NotWhiteSpace()`, `Length(n)`, `NotLength(n)`,
`MinLength(n)`, `MaxLength(n)` e `LengthInRange(min, max)`. O tamanho MUST ser contado em `char` (`string.Length`).

#### Scenario: NotWhiteSpace
- **GIVEN** `nome = "   "` e `x.NotWhiteSpace()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.NotWhiteSpace`

#### Scenario: NotEmpty aceita espaços
- **GIVEN** `nome = "   "` e `x.NotEmpty()`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: LengthInRange
- **GIVEN** `cep = "123"` e `x.LengthInRange(8, 9)`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.LengthInRange`

### Requirement: Limites de tamanho inclusivos
`MinLength(min)` e `MaxLength(max)` MUST aceitar um texto com o tamanho exatamente igual ao limite.

#### Scenario: MaxLength no limite
- **GIVEN** `codigo = "abc"` e `x.MaxLength(3)`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: MinLength no limite
- **GIVEN** `codigo = "abc"` e `x.MinLength(3)`
- **WHEN** a validação roda
- **THEN** o resultado é válido

### Requirement: Regras de string: prefixo, sufixo e conteúdo
O catálogo SHALL incluir `StartsWith(s)`, `DoesNotStartWith(s)`, `EndsWith(s)`, `DoesNotEndWith(s)`, `Contains(s)` e
`DoesNotContain(s)` (substring), ordinais por padrão, com sobrecarga de `StringComparison`.

#### Scenario: StartsWith ordinal
- **GIVEN** `codigo = "br-001"` e `x.StartsWith("BR")`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.StartsWith`

### Requirement: Regras de string: padrão
O catálogo SHALL incluir `Matches(padrão)` e `DoesNotMatch(padrão)`, aceitando `string` ou `Regex`.

#### Scenario: Matches
- **GIVEN** `cep = "12345-678"` e `x.Matches(@"\A\d{8}\z")`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Matches`

### Requirement: Padrão string sem backtracking
Um padrão passado como `string` MUST ser compilado com `RegexOptions.NonBacktracking` (imune a backtracking
catastrófico, sem timeout). Se ele usar um recurso que esse modo não suporta (lookaround, backreference), a
`NotSupportedException` MUST subir na declaração, e o dev passa um `Regex` próprio.

#### Scenario: Padrão string imune a backtracking catastrófico
- **GIVEN** `x.Matches(@"^(a+)+$")` e uma entrada de 50.000 letras `a` seguidas de `!`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Matches`, sem timeout e em tempo linear

#### Scenario: Recurso não suportado no padrão string
- **WHEN** a regra é declarada com `x.Matches(@"(?=a)b")` (lookahead)
- **THEN** uma `NotSupportedException` sobe e não vira erro de validação

### Requirement: Regex do dev
Um `Regex` passado pelo dev MUST ser usado como está, com as opções e o timeout dele; uma exceção de timeout dele MUST
subir (código do usuário).

#### Scenario: Timeout de um Regex do dev
- **GIVEN** `x.Matches(new Regex(padrao, RegexOptions.None, TimeSpan.FromMilliseconds(10)))` e uma entrada que estoura o tempo
- **WHEN** a validação roda
- **THEN** a `RegexMatchTimeoutException` sobe (código do usuário) e não vira erro de validação

### Requirement: Regras de string: formatos
O catálogo SHALL incluir `Email()` (verificação simples: um `@` que não está no início nem no fim), `CreditCard()`
(de 12 a 19 dígitos, com espaços e hífens aceitos, validados pelo algoritmo de Luhn) e `EnumName<TEnum>(ignoreCase)` (o
texto é o nome de um único membro do enum; números e listas de nomes falham).

#### Scenario: CreditCard sem dígitos
- **GIVEN** `numero = " - "` e `x.CreditCard()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.CreditCard`

#### Scenario: EnumName com número
- **GIVEN** `tipo = "1"`, `x.EnumName<TipoPessoa>(ignoreCase: true)` e existe um membro de valor 1
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.EnumName`

#### Scenario: Email simples
- **GIVEN** `email = "fulano@"` e `x.Email()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Email`

#### Scenario: CreditCard com Luhn
- **GIVEN** `numero = "4111 1111 1111 1111"` e `x.CreditCard()`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: EnumName sem diferenciar maiúsculas
- **GIVEN** `tipo = "juridica"`, `x.EnumName<TipoPessoa>(ignoreCase: true)` e `TipoPessoa.Juridica` existe
- **WHEN** a validação roda
- **THEN** o resultado é válido

### Requirement: Regras de coleção
Para coleções, o catálogo SHALL incluir `Empty()`, `NotEmpty()`, `Count(n)`, `NotCount(n)`, `MinCount(n)`,
`MaxCount(n)`, `CountInRange(min, max)`, `Contains(item)`, `DoesNotContain(item)`, `DoesNotContainNull()` e
`DoesNotContainDuplicate()` (as de item com sobrecarga de `IEqualityComparer`).

#### Scenario: NotEmpty em lista
- **GIVEN** `itens = []` e `x.NotEmpty()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.NotEmpty`

#### Scenario: Duplicados
- **GIVEN** `tags = ["a", "b", "a"]` e `x.DoesNotContainDuplicate()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.DoesNotContainDuplicate`

### Requirement: Regras de coleção sobre string
Sobre `string`, as regras de string com o mesmo nome (`Empty`, `NotEmpty`, `Contains(string)`) MUST prevalecer sobre as
de coleção, e a família `Count` (`Count`, `NotCount`, `MinCount`, `MaxCount`, `CountInRange`) MUST NOT compilar, com um
erro que indica a regra equivalente da família `Length`.

#### Scenario: Regra de string vence a de coleção
- **GIVEN** `nome = "abc"` e `x.Contains("b")`
- **WHEN** a validação roda
- **THEN** a comparação é de substring e o resultado é válido

#### Scenario: Família Count bloqueada em string
- **WHEN** o dev escreve `nome.Ensure().That(x => x.MinCount(2))` com `nome` do tipo `string`
- **THEN** o código não compila (`CS0619`), com um erro que indica a regra equivalente (`MinLength`)

### Requirement: Regras de pertinência
Para qualquer tipo, o catálogo SHALL incluir `In(colecao)` e `NotIn(colecao)`, que verificam se o valor pertence (ou
não) à coleção informada, com sobrecarga de `IEqualityComparer<T>`.

#### Scenario: In
- **GIVEN** `uf = "XX"` e `x.In(["SP", "RJ", "MG"])`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.In`

### Requirement: Regras de enum
Para enums (e enums anuláveis), o catálogo SHALL incluir `Defined()` (o valor é um membro definido),
`HasFlag(flag)` e `DoesNotHaveFlag(flag)`. Num enum marcado com `[Flags]`, `Defined()` MUST aceitar qualquer combinação
de membros definidos e MUST falhar se houver algum bit que não pertence a nenhum membro. O valor `0` só é aceito se
houver um membro `0`.

#### Scenario: Zero sem membro zero
- **GIVEN** `[Flags] enum Canal { Email = 1, Sms = 2 }`, `canal = (Canal)0` e `x.Defined()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Defined`

#### Scenario: Combinação de flags
- **GIVEN** `[Flags] enum Acesso { Nenhum = 0, Leitura = 1, Escrita = 2 }`, `acesso = Acesso.Leitura | Acesso.Escrita` e `x.Defined()`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: Bit desconhecido em flags
- **GIVEN** o mesmo enum, `acesso = (Acesso)4` e `x.Defined()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Defined`

#### Scenario: Enum fora do intervalo
- **GIVEN** `nivel = (NivelErro)4`, sem membro 4, e `x.Defined()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Defined`

### Requirement: Regras de ponto flutuante
Para `float` e `double` (e anuláveis), o catálogo SHALL incluir `NotNaN()` e `NotInfinity()`.

#### Scenario: NaN
- **GIVEN** `media = double.NaN` e `x.NotNaN()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.NotNaN`

### Requirement: Regras de data e hora
Para `DateTime`, `DateTimeOffset`, `DateOnly` e `TimeOnly` (e anuláveis), o catálogo SHALL incluir `GreaterThan(v)`,
`LessThan(v)`, `Min(v)`, `Max(v)`, `InRange(min, max)` e `InRangeExclusive(min, max)`. Para `DateTime`, SHALL incluir
também `KindSpecified()` e `KindUnspecified()`, que verificam o `DateTime.Kind`. A comparação de `DateTime` MUST ser a do
.NET, sem converter valores com `Kind` diferentes.

#### Scenario: Data no intervalo
- **GIVEN** `entrega = new DateOnly(2026, 12, 25)` e `x.InRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 20))`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.InRange`, com `{Min}` e `{Max}` formatados como datas na cultura da mensagem

#### Scenario: Data futura
- **GIVEN** `agendamento = DateTimeOffset.UtcNow.AddDays(-1)` e `x.GreaterThan(DateTimeOffset.UtcNow)`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.GreaterThan`

#### Scenario: Intervalo exclusivo de horário
- **GIVEN** `hora = new TimeOnly(18, 0)` e `x.InRangeExclusive(new TimeOnly(8, 0), new TimeOnly(18, 0))`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.InRangeExclusive`

#### Scenario: Kind não especificado
- **GIVEN** `quando = new DateTime(2026, 1, 1)` (Kind = Unspecified) e `x.KindSpecified()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.KindSpecified`

### Requirement: Regras de URI
Para `Uri`, o catálogo SHALL incluir `Absolute()`, `Relative()`, `Scheme(s)`, `NotScheme(s)`, `Http()` (aceita `http` e
`https`) e `Https()` (só `https`). Uma URI relativa não tem esquema: `Scheme`, `Http` e `Https` MUST falhar sobre ela,
sem lançar exceção.

#### Scenario: Http aceita https
- **GIVEN** `url = new Uri("https://exemplo.com")` e `x.Http()`
- **WHEN** a validação roda
- **THEN** o resultado é válido

#### Scenario: URI relativa
- **GIVEN** `url = new Uri("/a", UriKind.Relative)` e `x.Https()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Https`, sem `InvalidOperationException`

#### Scenario: Exige HTTPS
- **GIVEN** `url = new Uri("http://exemplo.com")` e `x.Https()`
- **WHEN** a validação roda
- **THEN** existe o erro `Ensure.Https`

### Requirement: Regra livre Must
O catálogo SHALL incluir `Must(predicado, code, message)`, em que `message` é uma `EnsureMessage` (ver
`ensure-errors`, Requirement: Tipos de mensagem): `LiteralMessage`, `LocalizedMessage` ou uma implementação do dev.
`message` MUST NOT ser null (`ArgumentNullException` na declaração). A biblioteca MUST NOT procurar a mensagem de um
`Must` nas suas tabelas embutidas. O `code` MUST NOT usar o prefixo reservado `Ensure.`.

#### Scenario: Regra personalizada com texto literal
- **GIVEN** a regra `r.Must(v => CpfValidator.IsValid(v), code: "Cpf", message: new LiteralMessage("{Name} não é um CPF válido"))` sobre `doc.Ensure(o => o.Name("Documento"))`
- **WHEN** ela falha
- **THEN** o erro tem `Code = "Cpf"` e `Message = "Documento não é um CPF válido"`

#### Scenario: Mensagem como string
- **WHEN** o dev escreve `x.Must(v => v.Length > 0, code: "C", message: "texto")`
- **THEN** o código não compila (a mensagem é sempre uma `EnsureMessage`)

#### Scenario: Mensagem nula
- **WHEN** um `Must` é declarado com `message: null`
- **THEN** a biblioteca lança `ArgumentNullException` na declaração

#### Scenario: Regra personalizada
- **GIVEN** a regra `r.Must(v => CpfValidator.IsValid(v), code: "Cpf", message: new LocalizedMessage("empresa.cpf"))`
- **WHEN** ela falha
- **THEN** o erro tem `Code = "Cpf"` e a mensagem vem da chave `empresa.cpf`

#### Scenario: Chave não encontrada
- **GIVEN** um `Must` com `new LocalizedMessage("empresa.cpf")` e nenhuma tabela com essa chave
- **WHEN** ele falha
- **THEN** a mensagem do erro é `"empresa.cpf"`

#### Scenario: Prefixo reservado
- **WHEN** um `Must` é declarado com `code: "Ensure.Cpf"`
- **THEN** a biblioteca rejeita a declaração com uma exceção de argumento

### Requirement: Fora do catálogo da v1
A v1 MUST NOT incluir: guards de estado (`Operation`, `Support`, `Disposal`), `Require<TException>`, `Clone`, `Wrap`,
`Same`/`NotSame`, `NotAllNull`, `ContainsNull`, `Compatible`/`Cast`/`Type`, guards de `MailAddress`, comparações entre
propriedades nas regras (usa-se `Must` no objeto pai) e as variantes de infinito positivo/negativo e igualdade aproximada.

#### Scenario: Comparação entre propriedades via Must no pai
- **GIVEN** `periodo.Ensure().That(p => p.Must(x => x.Fim > x.Inicio, code: "Periodo.Ordem", message: new LocalizedMessage("periodo.ordem")))`
- **AND** `Fim < Inicio`
- **WHEN** a validação roda
- **THEN** existe um erro com `Code = "Periodo.Ordem"` e `Path = "periodo"`

#### Scenario: Sem regra com seletor de outra propriedade
- **WHEN** os métodos públicos de regra da biblioteca são inspecionados (reflexão)
- **THEN** nenhum recebe um seletor (`Func<,>` ou `Expression<>`) de outra propriedade como limite de comparação
