# Ensurance

Biblioteca de guard e validação para .NET 10. A API é fluente, devolve o valor já validado e reúne os erros, que você
recebe como exceção ou como resultado.

> **Em desenvolvimento.** O núcleo funciona e tem testes, mas a API ainda pode mudar e o pacote não está no NuGet.

## Exemplos

### Validar e receber o valor

```csharp
using Ensurance;

string? entrada = " Ana ";

string nome = entrada.Ensure()
    .That(n => n.Filled().MaxLength(100))
    .Modify(n => n.Trim())
    .GetOrThrow();                          // "Ana"
```

`entrada` é `string?`, mas `nome` é `string`: depois do `Filled()` ou do `NotNull()`, o compilador sabe que o valor não é
null. Se a validação falhar, o `GetOrThrow()` lança uma `EnsureException` com todos os erros encontrados.

### Receber os erros sem exceção

```csharp
var codigo = "abcde";

var resultado = codigo.Ensure()
    .That(c => c.Matches(@"\A\d+\z").MaxLength(3))
    .ToResult();

if (resultado is Invalid<string> invalido)
{
    foreach (var erro in invalido.Errors)
    {
        Console.WriteLine($"{erro.Path}: {erro.Code}");
    }
}

// codigo: Ensure.Matches
// codigo: Ensure.MaxLength
```

O nome `codigo` vem do próprio código, sem `nameof`.

### Parar no primeiro erro que importa

```csharp
string? texto = "30";

int idade = texto.Ensure()
    .That(t => t.NotNull().Matches(@"\A\d{1,3}\z").Critical())
    .Modify(t => int.Parse(t))
    .That(i => i.InRange(0, 150))
    .GetOrThrow();                          // 30
```

Os erros normais se acumulam. Um erro crítico interrompe as regras seguintes do mesmo `That` e impede o `Modify`: aqui, o
`int.Parse` só roda se o texto tiver apenas dígitos. `NotNull` e `Filled` já são críticos.

### Esquecer o resultado não compila

```csharp
nome.Ensure().That(n => n.MaxLength(100));  // erro ENS001: o retorno foi descartado
```

Um analisador Roslyn, incluído no pacote, impede que os erros de uma validação se percam em silêncio.

## O que já funciona

| Área | Situação |
|---|---|
| Regras `NotNull`, `Filled`, `MinLength`, `MaxLength`, `Matches`, `DoesNotMatch`, `InRange`, `Positive` | Pronto |
| `Critical`, `Modify`, `ToResult`, `GetOrThrow` | Pronto |
| Analisador `ENS001` | Pronto |
| Objetos aninhados e coleções (`Member`, `Each`, `When`) | Planejado |
| Mensagens em português, inglês, espanhol e chinês | Planejado |
| Regras próprias (`Must`) e o restante do catálogo de regras | Planejado |
| Validar vários valores juntos (`Combine`) | Planejado |

Por enquanto, cada erro traz o código da regra, o nome e o caminho do valor, mas ainda não uma mensagem de texto. A lista
completa está em [`tasks.md`](openspec/changes/add-core-ensure-api/tasks.md).

## Como o projeto é feito

- **Especificação primeiro**: os requisitos são escritos em cenários antes do código, com
  [OpenSpec](openspec/changes/add-core-ensure-api/specs/), e as decisões ficam registradas no
  [`design.md`](openspec/changes/add-core-ensure-api/design.md).
- **TDD controlado**: os testes são escritos, precisam falhar e ficam congelados enquanto o código é implementado.
- **Teste de mutação**: na primeira seção do núcleo, os testes detectaram os 76 defeitos introduzidos pelo Stryker.NET
  ([relatório](openspec/changes/add-core-ensure-api/mutacao/1.5.md)).
- **Desenvolvimento com IA**: uso o Claude Code para escrever código e testes. Um agente independente revisa cada tarefa
  ([pareceres](openspec/changes/add-core-ensure-api/pareceres/)), e as decisões e a revisão final são minhas.

## Compilar e testar

Requer o SDK do .NET 10 (10.0.400 ou mais recente da linha 10.0).

```bash
git clone https://github.com/crstnsz/ensurance.git
cd ensurance
dotnet test
```

## Licença

[MIT](LICENSE)
