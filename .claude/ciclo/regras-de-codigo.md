# Regras de código

> **Verificado.** Só o usuário altera este arquivo.
> Lidas na etapa 1 da skill `ciclo` e aplicadas na fase REFATORAR a todo código de produção que a tarefa criou ou
> alterou. As regras não têm exceções: se uma regra atrapalha um caso real, a regra muda (pelo usuário), o código não
> a contorna. Conflito com o design ou com uma spec: parar e levar ao usuário.

## Estilo funcional (primeiro)

O código é escrito primeiro como expressões: funções puras, dados imutáveis, lambdas, `switch` de expressão e ternário.

**F1. Corpo de expressão sempre que o corpo é uma expressão.** Métodos, propriedades e construtores de uma expressão
usam `=>`.
*Por quê:* o código lê como cálculo, não como sequência de passos.

**F2. Escolher um valor é `switch` de expressão ou ternário.** Sem `if`/`else` e sem `switch` de comando. O ternário
tem só duas saídas e não é aninhado; com três saídas ou mais, `switch` de expressão com pattern matching.
*Por quê:* toda escolha devolve um valor, e o compilador avisa quando um caso fica de fora.

```csharp
// sim
internal static bool Skips<T>(T? value, bool cancelled)
    => cancelled
    || value is null;

internal static string Describe(Scope scope) => scope switch
{
    Scope.Branch   => "ramo",
    Scope.Subtree  => "subárvore",
    Scope.Disabled => "desligado",
    _              => throw new UnreachableException(),
};

// não
if (cancelled) return true;
if (value is null) return true;
return false;
```

**F3. Validação de argumento por expressão.** `ArgumentNullException.ThrowIfNull`, `ArgumentOutOfRangeException.ThrowIf*`
ou `?? throw`, nunca `if (...) throw`.
*Por quê:* a guarda cabe na mesma expressão que usa o valor.

**F4. Dados imutáveis.** Campos `readonly`, `struct`s `readonly`, `record` para dados, coleções imutáveis. Uma variável
local nunca é reatribuída (sem `x = ...` depois da declaração, sem `++`/`+=`). Para "mudar", cria-se um valor novo
(`with`, um `struct` novo).
*Por quê:* o valor de um nome nunca muda, então dá para ler qualquer linha sem rastrear o histórico.

**F5. Funções puras separadas dos efeitos.** Um método que calcula não tem efeito colateral. Os únicos efeitos da
biblioteca (registrar um erro, trocar o registro global de mensagens) ficam em tipos nomeados para isso.
*Por quê:* a parte pura é testada só com entrada e saída.

**F6. Lambdas da biblioteca são `static`.** O estado de que a lambda precisa chega por argumento (padrão `TState`),
nunca por captura.
*Por quê:* lambda `static` não aloca closure (R12), e o compilador impede a captura sem querer.

**F7. Percorrer acumulando é `Aggregate` com lambda `static`, nos dois caminhos.** O estado inteiro (erros, índice,
argumentos) vai no acumulador, um `struct` ou uma tupla, e cada passo devolve um valor novo (F4). Os outros operadores
do LINQ ficam no caminho do erro. Um `foreach` não altera variáveis de fora dele.
*Por quê:* acumular num `foreach` exige reatribuir variáveis (F4). O `Aggregate` com lambda `static` não cria closure nem
iterador: só pode alocar o enumerador da própria coleção, que a spec aceita no `Each` (decidido em 2026-12-30).

## Responsabilidade única (S)

**R1. Uma família de regras por arquivo.** As regras embutidas ficam em `src/Ensurance/Rules/`, um arquivo por família
(`NullRules.cs`, `StringRules.cs`, `NumericRules.cs`, `CollectionRules.cs`...), seguindo os Requirements de
`ensure-rules`.
*Por quê:* uma regra nova ou corrigida toca um único arquivo, e o catálogo fica legível.

**R2. Um tipo por arquivo, com o mesmo nome.** `Rules<T, N, L>` fica em `Rules.cs`; tipos aninhados ficam com o tipo
que os contém (`Step.None` em `Step.cs`).
*Por quê:* achar um tipo pelo nome do arquivo, sempre.

**R3. Cada mecanismo num tipo interno próprio.** Formatação de placeholders, resolução de cultura, montagem do path
(normalização do D1), registro de tabelas e coletor de erros são tipos separados, cada um testável sozinho.
*Por quê:* são as partes com mais casos de borda; misturadas, ninguém testa uma sem a outra.

## Aberto para extensão (O)

**R4. O motor não conhece regras.** A cadeia, a gravidade, os ramos e o coletor não referenciam nenhuma regra embutida
específica (nem pelo nome, nem pelo código `Ensure.*`).
*Por quê:* acrescentar uma regra nunca exige editar o motor.

**R5. Um único ponto interno de criação de regra.** Toda regra embutida passa pelo mesmo método interno (valor,
predicado, código, argumentos dos placeholders, gravidade). Nenhuma regra mexe no coletor ou no contexto do ramo
diretamente.
*Por quê:* null, crítico, `WithMessage` e path ficam num lugar só, iguais para todas as regras.

## Substituição (L)

**R6. Subtipos cumprem o contrato da base.** Nenhum membro herdado ou implementado lança
`NotSupportedException`/`NotImplementedException`, e nenhum devolve null onde o contrato diz que não pode
(`EnsureMessage`, `IMessageSource`, `EnsureResult<T>`).
*Por quê:* quem recebe a base não precisa saber qual é o subtipo.

## Interfaces enxutas (I)

**R7. Interface pública só em ponto de extensão do usuário, com o menor contrato possível.** Hoje: `IMessageSource`
(um método). Uma interface pública nova exige uma decisão no design.
*Por quê:* toda interface pública é contrato para sempre.

## Inversão de dependência (D)

**R8. Sem interface nem injeção no caminho da validação.** Dependências internas são tipos concretos `internal sealed`
ou estáticos. O que varia por chamada (fonte de mensagens, cultura) chega por parâmetro, não por serviço global.
*Por quê:* interface e injeção alocam e impedem os `struct`s (design D6).

**R9. Estado estático mutável só nestes três lugares:** o registro do `EnsureMessages` (D10), o cache de `Regex` por
padrão (D5) e o cache de máscara de enum (D4). Os três são imutáveis por dentro ou thread-safe.
*Por quê:* estado global escondido quebra testes em paralelo e uso concorrente.

## Superfície pública

**R10. Todo tipo nasce `internal sealed`.** Público só os tipos da tabela do D10; um tipo público novo exige mudar o
design antes.
*Por quê:* o que é público não pode mais mudar sem quebrar quem usa.

**R11. Todo membro público tem XML doc com `<example>`.**
*Por quê:* a documentação dos métodos é o primeiro lugar onde o dev olha (decidido nas revisões).

## Desempenho (design D6)

**R12. O caminho válido não aloca.** No código que roda quando o valor é válido não pode haver: operador do LINQ
diferente do `Aggregate` da F7, interpolação ou `string.Format`, lambda que captura variável, boxing (`object`, interface
sobre `struct`), arrays `params`, criação de coleções. Tudo isso só no caminho do erro. O enumerador da coleção do
usuário, no `Each`, não conta: é alocação do código dele.
*Por quê:* a validação roda em todo construtor e todo endpoint.

**R13. `Ensuring`, `Rules` e as opções são `readonly struct` pequenos:** valor + referências, nenhum campo além do que
o design pede.
*Por quê:* `struct` grande copiado a cada regra custa CPU (risco do D6).

## Código do usuário

**R14. Nenhum `try/catch` envolve chamada a delegate, tipo ou `ToString()` do usuário.**
*Por quê:* o código do usuário sempre sobe (proposal, regra geral).

## Legibilidade

**R15. Identificadores em inglês; comentários, mensagens e XML docs em pt-BR.** (CLAUDE.md)

**R16. Comentário explica o porquê, nunca o quê.** Sem código morto, sem `TODO`, sem código comentado.
*Por quê:* o que o código faz, o código diz; o porquê se perde.

**R17. Método com mais de 30 linhas é dividido.**
*Por quê:* método longo esconde mais de uma responsabilidade (R3).

**R20. Complexidade ciclomática ≤ 9 por método, medida pelo CA1502.** O build quebra acima disso
(`CodeMetricsConfig.txt` com `CA1502: 9`, severidade `error` em `src/**`). Vale a contagem do CA1502: cada `if`,
ternário, `&&`, `||`, `??`, `?.` e `case` soma 1; um `switch` de expressão inteiro conta 1, qualquer que seja o número
de braços (medido no SDK 10.0.400).
*Por quê:* método com muitos caminhos é difícil de testar por inteiro. O `switch` de expressão fica fora da conta
porque é legível mesmo longo (decidido pelo usuário em 2026-12-23; revisar se algum dia ficar ruim).

## Testes

**R18. Um teste por cenário da spec, com o nome do cenário.** `Arrange/Act/Assert` separados por linha em branco.
Além deles, só os testes que a task pede (propriedade, contrato das regras, referência externa, pacote e API pública;
design D24) e os criados a partir de mutantes sobreviventes (design D23). O nome diz a propriedade ou o defeito coberto.
*Por quê:* rastrear teste ↔ cenário sem abrir o código.

**R19. Testes não dependem da ordem de execução.** Nenhum teste deixa estado global alterado para o próximo.
*Por quê:* o xUnit roda em paralelo (ver revisão de 2026-12-23, item 7).
