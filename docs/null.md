# Null e tipos anuláveis

As regras ignoram o null: `MaxLength(30)` sobre um valor null não falha. Só duas reprovam o null, as duas com erro crítico:

- `NotNull()`, para qualquer tipo;
- `Filled()`, para `string`.

Um campo opcional, portanto, não precisa de nada especial:

```csharp
string? apelido = null;

string? resultado = apelido.Ensure()
    .That(a => a.MaxLength(30))
    .GetOrThrow();

// null
```

## `Filled()` é o `NotNull()` das strings

O `Filled()` reprova null, `""` e texto só com espaços. Nos três casos existe um erro só, crítico, e as regras seguintes do
mesmo `That` são puladas:

```csharp
string? nome = "   ";

var resultado = nome.Ensure()
    .That(n => n.Filled().Matches(@"\A[A-Z]"))
    .ToResult();

// Ensure.Filled (crítico)
```

Não é preciso escrever `NotNull().Filled()`, a menos que você queira um código de erro próprio para o null
(`Ensure.NotNull`). Como o erro é crítico, um `Modify` depois do `Filled()` não recebe um texto não preenchido.

O `Filled()` só confere, não altera o valor: `"  Ana  "` passa e continua com os espaços. Para removê-los, use
`.Modify(n => n.Trim())`.

## A referência sai anulável sem `NotNull()`

O C# não permite que a biblioteca diferencie `string` de `string?` na entrada. Por isso, toda referência entra como
anulável, mesmo que você a tenha declarado como não anulável:

```csharp
string titulo = "Dom Casmurro";

string resultado = titulo.Ensure()
    .That(t => t.MaxLength(100))
    .GetOrThrow();

// warning CS8600: o GetOrThrow() devolve string?
```

Acrescente `NotNull()` ou `Filled()`, e a saída passa a ser `string`:

```csharp
string titulo = "Dom Casmurro";

string resultado = titulo.Ensure()
    .That(t => t.NotNull().MaxLength(100))
    .GetOrThrow();

// "Dom Casmurro"
```

O `NotNull()` também protege em execução: um `string` declarado como não anulável ainda pode chegar null de código sem
anotações ou de uma desserialização.

Os tipos-valor não têm essa limitação: `int` entra e sai como `int`, e `int?` sai como `int` depois do `NotNull()`.

## Métodos genéricos

Num método genérico, `valor.Ensure()` precisa saber se `T` é uma referência ou um tipo-valor. Sem isso, não compila:

```csharp
static T Obrigatorio<T>(T valor)
    => valor.Ensure().That(v => v.NotNull()).GetOrThrow();

// erro CS0452
```

Acrescente `where T : class` ou `where T : struct`. Se precisar dos dois, escreva duas versões:

```csharp
static class Guarda
{
    public static T Obrigatorio<T>(T? valor)
        where T : class
        => valor.Ensure().That(v => v.NotNull()).GetOrThrow();

    public static T Obrigatorio<T>(T? valor)
        where T : struct
        => valor.Ensure().That(v => v.NotNull()).GetOrThrow();
}
```

O nome do valor no erro vem da expressão antes do `.Ensure()`. Dentro desses métodos ele é sempre `valor`, e não o nome da
variável de quem chamou.

A limitação só existe dentro de métodos genéricos. Com tipos concretos, `Ensure()` funciona sem nenhuma restrição.
