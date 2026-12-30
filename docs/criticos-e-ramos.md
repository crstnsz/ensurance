# Erros críticos e ramos

Uma regra que falha registra um erro **normal** ou **crítico**:

- **Normal**: a validação continua, e os erros se acumulam. É o padrão.
- **Crítico**: as regras seguintes do mesmo `That` são puladas, e os `Modify` seguintes não rodam.

`NotNull` e `Filled` já são críticos. Qualquer outra regra se torna crítica com `.Critical()` logo depois dela:

```csharp
var codigo = "abcde";

var resultado = codigo.Ensure()
    .That(c => c.Matches(@"\A[0-9]+\z").Critical().MaxLength(3))
    .ToResult();

// Ensure.Matches (crítico)
```

O `MaxLength(3)` também falharia, mas não chega a ser avaliado. Sem o `.Critical()`, os dois erros apareceriam.

O `.Critical()` vale só para a regra imediatamente anterior, e só tem efeito se ela falhar. Para acumular os erros normais
e ainda assim parar no crítico, deixe a regra crítica por último:

```csharp
var codigo = "abcde";

var resultado = codigo.Ensure()
    .That(c => c.MaxLength(3).Matches(@"\A[0-9]+\z").Critical())
    .ToResult();

// Ensure.MaxLength
// Ensure.Matches (crítico)
```

## O que um crítico interrompe

| Depois do erro crítico | O que acontece |
|---|---|
| Regras seguintes do mesmo `That` | Puladas |
| Próximo `That`, sem `Modify` no meio | Roda normalmente |
| Próximo `Modify`, mesmo com outros `That` antes dele | Não roda |
| Tudo o que vem depois de um `Modify` que não rodou | Nenhuma regra é avaliada, porque não existe valor transformado |

Os erros já registrados nunca se perdem: todos chegam ao `ToResult()` ou ao `GetOrThrow()`.

Mesmo depois de um `Modify` que não rodou, os lambdas dos `That` são chamados, sem avaliar as regras. Assim, um argumento
inválido, como `InRange(10, 1)`, sempre lança exceção, com qualquer valor de entrada.

## Cada `That` é um ramo

Um crítico para o `That` em que ocorreu, mas o próximo `That` começa do zero:

```csharp
var codigo = "ab";

var resultado = codigo.Ensure()
    .That(c => c.Matches(@"\A[0-9]+\z").Critical().MaxLength(1))
    .That(c => c.MinLength(5))
    .ToResult();

// Ensure.Matches (crítico)
// Ensure.MinLength
```

Use um `That` só quando uma regra depende da anterior, e vários quando os grupos são independentes e você quer os erros de
todos.

### `NotNull` em um `That` separado

O `NotNull` só protege as regras do próprio `That`. Separá-lo pode gerar dois erros para o mesmo problema:

```csharp
string? nome = null;

var resultado = nome.Ensure()
    .That(n => n.NotNull())
    .That(n => n.Filled())
    .ToResult();

// Ensure.NotNull (crítico)
// Ensure.Filled (crítico)
```

Isso acontece porque o `Filled` também reprova o null. As outras regras ignoram o null e não repetem o erro. Aqui, basta
o `Filled()`:

```csharp
string? nome = null;

var resultado = nome.Ensure()
    .That(n => n.Filled())
    .ToResult();

// Ensure.Filled (crítico)
```

O `Modify` não tem esse problema: um crítico em **qualquer** `That` anterior impede que ele rode.
