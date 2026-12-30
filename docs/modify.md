# Transformar o valor com `Modify`

O `Modify` troca o valor da cadeia pelo resultado de uma função, que pode ter outro tipo. Os `That` seguintes validam o
valor novo, e os erros se somam aos anteriores.

```csharp
string? titulo = "  Dom Casmurro  ";

string resultado = titulo.Ensure()
    .That(t => t.Filled())
    .Modify(t => t.Trim())
    .That(t => t.MaxLength(100))
    .GetOrThrow();

// "Dom Casmurro"
```

## A armadilha: `Modify` sem `.Critical()`

**Só um erro crítico impede o `Modify`.** Depois de um erro normal, ele roda com o valor já reprovado:

```csharp
string? texto = "abc";

var resultado = texto.Ensure()
    .That(t => t.NotNull().Matches(@"\A[0-9]{1,3}\z"))
    .Modify(t => int.Parse(t))
    .ToResult();

// lança FormatException
```

O `Matches` registra o erro, mas não interrompe a cadeia. O `int.Parse("abc")` lança `FormatException`, que sobe para quem
chamou, e o erro de validação se perde. O Ensurance nunca captura exceções do seu código.

Se a transformação depende de uma regra, torne essa regra crítica:

```csharp
string? texto = "abc";

var resultado = texto.Ensure()
    .That(t => t.NotNull().Matches(@"\A[0-9]{1,3}\z").Critical())
    .Modify(t => int.Parse(t))
    .That(i => i.InRange(0, 150))
    .ToResult();

// Ensure.Matches (crítico)
```

A regra crítica precisa cobrir tudo o que faria a transformação falhar. Com `int.Parse`, dois detalhes do padrão importam:

- **Tamanho**: `[0-9]+` aceita `"99999999999"`, que não cabe num `int` e lança `OverflowException`. O `{1,3}` evita isso.
- **Dígitos**: em .NET, `\d` aceita dígitos de outros alfabetos, como `"٣"`, que o `int.Parse` recusa com
  `FormatException`. O `[0-9]` aceita só os que ele entende.

`NotNull` e `Filled` já são críticos e não precisam de `.Critical()`. Veja também
[o que um crítico interrompe](criticos-e-ramos.md#o-que-um-crítico-interrompe).

## Null e valor padrão

Sem `NotNull()` nem `Filled()` antes, o `Modify` também roda quando o valor é null, e a função recebe o null. Isso permite
trocá-lo por um valor padrão:

```csharp
int? idade = null;

int resultado = idade.Ensure()
    .Modify(i => i ?? 18)
    .That(i => i.InRange(0, 150))
    .GetOrThrow();

// 18
```

Se a função devolve uma referência, como `string`, a saída continua anulável, mesmo com o valor padrão. Um `NotNull()`
depois resolve:

```csharp
string? apelido = null;

string resultado = apelido.Ensure()
    .Modify(a => a ?? "sem apelido")
    .That(a => a.NotNull().MaxLength(30))
    .GetOrThrow();

// "sem apelido"
```

Para manter o null, trate-o na função com `?.`:

```csharp
string? apelido = null;

string? resultado = apelido.Ensure()
    .Modify(a => a?.Trim())
    .That(a => a.MaxLength(30))
    .GetOrThrow();

// null
```

Se você escrever `a.Trim()` numa cadeia que pode ser null, o compilador avisa com `CS8602`. Ignorar o aviso leva a uma
`NullReferenceException` quando o valor for null.

O tipo de saída depende da cadeia e do que a função devolve:

| Cadeia | A função devolve | Saída |
|---|---|---|
| Pode ser null | `string` ou `string?` | `string?` |
| Pode ser null | `int` | `int` |
| Pode ser null | `int?` | `int?` |
| Não anulável | `string` | `string` |
| Não anulável | `int` | `int` |

`string` e `int` representam aqui qualquer tipo de referência e qualquer tipo-valor.

## Quando o `Modify` devolve null

Um `Modify` que devolve null não lança exceção nem registra erro: o null segue na cadeia. Numa cadeia não anulável, o
compilador avisa quando a função pode devolver null. Se você silenciar o aviso com `!`, o tipo de saída diz "não anulável",
mas o valor pode ser null. Teste-o com `NotNull()` antes do próximo `Modify` ou do fim da cadeia:

```csharp
var apelidos = new Dictionary<string, string> { ["Ana"] = "Aninha" };
string? nome = "Bia";

var resultado = nome.Ensure()
    .That(n => n.NotNull())
    .Modify(n => apelidos.GetValueOrDefault(n)!)
    .That(a => a.NotNull())
    .Modify(a => a.ToUpperInvariant())
    .ToResult();

// Ensure.NotNull (crítico)
```

Sem o segundo `NotNull()`, o `a.ToUpperInvariant()` lançaria `NullReferenceException`. Sem ele e sem o segundo `Modify`, o
`GetOrThrow()` devolveria null como se fosse uma `string` válida.
