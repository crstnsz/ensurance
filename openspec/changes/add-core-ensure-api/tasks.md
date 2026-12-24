# Tasks

> Cada task é implementada por um ciclo da skill `/ciclo` (testes → falham → congela → código → passam → refatora contra `.claude/ciclo/regras-de-codigo.md` → marca). A
> verificação de cada task é o conjunto de cenários das specs citados nela, transformados em testes. Tasks marcadas
> **(sem teste)** não passam pelo ciclo: só o usuário pode concluí-las com `concluir-sem-teste`.
> **Ordem**: cada cenário fica na task em que a última peça que ele usa aparece, e em uma só. Quando um Requirement se
> divide entre tasks, a task cita os cenários dela. Uma task nunca é só conferência: o `congelar` exige testes que falhem.
> Os cenários "não compila" usam o helper de compilação com Roslyn criado na task 1.3 (design D8, item 25).
> A documentação vai para `docs/` (guia) e para os XML docs dos métodos públicos, com exemplos.

## 1. Esqueleto, nullability e regras básicas

- [ ] 1.1 Criar `Directory.Build.props` (TFM `net10.0`, nullable habilitado, warnings como erro, complexidade ciclomática ≤ 9 por método em `src/**`: `CodeMetricsConfig.txt` com `CA1502: 9` como `AdditionalFiles` e `dotnet_diagnostic.CA1502.severity = error` no `.editorconfig`; o CA1502 não conta os braços do `switch` de expressão, decidido em 2026-12-23), a solução, `tests/Ensurance.Tests` (xUnit) e `src/Ensurance` (com `IsAotCompatible=true`, design D19), com o esqueleto vertical para tipos de referência: `Ensure()` com `[CallerArgumentExpression]`, `Ensuring<T, N>` e `Rules<T, N, L>` como `struct` (design D3, D6, D10), `That`, `NotNull`, erro cru interno (design D15), `ToResult()` com `Valid<T>`/`Invalid<T>` e `EnsureError` (`Name`, `Path`, `Code`, `IsCritical`; o `Message` entra na 5.1); verificar com os Requirements de ensure-pipeline: "Entrada por extensão" (só "Nome de variável"); de ensure-rules: "Regras de null" (só "NotNull com string")
- [ ] 1.2 Implementar `MinLength`, `MaxLength` e `Matches`/`DoesNotMatch` (`NonBacktracking` para padrão `string`, cache de `Regex` por padrão, `Regex` do dev como está; design D5), com os erros normais acumulando; verificar com os Requirements de ensure-pipeline: "Estágio That"; de ensure-rules: "Regras ignoram null" (só "Campo opcional"), "Argumentos inválidos lançam exceção" (só "Argumento inválido com valor null", "Argumento inválido depois de um crítico"; design D21), "Gravidade das regras" (só "NotNull para a cadeia"), "Regras de string: padrão", "Padrão string sem backtracking", "Regex do dev"
- [ ] 1.3 Implementar as entradas de tipo-valor (`T?` e `T`), `Positive` (`INumber<T>`, design D4), `InRange` e o `GetOrThrow()` básico (devolve o valor ou lança `EnsureException : ArgumentException` com `Errors`; a `Message` entra na 7.1); criar o helper de testes de compilação com Roslyn (design D8, item 25), que exige o código do diagnóstico esperado; medir a alocação com `GC.GetAllocatedBytesForCurrentThread()` depois de aquecer (design D6, D15); verificar com os Requirements de ensure-pipeline: "Entrada por extensão" (só "Nome de expressão"), "Inferência de nullability" (só "Tipo inferido no That", "Tipo-valor anulável sem Modify"), "Referência entra como anulável", "Zero alocação no caminho válido"; de ensure-rules: "Regras ignoram null" (só "Tipo-valor anulável"), "Argumentos inválidos lançam exceção" (só "Intervalo invertido"), "Regras de null" (só "NotNull muda o tipo"), "Regras de comparação" (só "InRange inclusivo", "Positive em decimal"); de ensure-outcomes: "ToResult e o tipo de resultado" (só "Resultado válido", "Resultado inválido")
- [ ] 1.4 Implementar `Filled` (null vira `""`, erro normal, muda o tipo); verificar com os Requirements de ensure-rules: "Regra Filled" (só "Filled com null", "Filled com espaços", "Filled sobre null seguido de outra regra", "Parar no null com NotNull")

## 2. Gravidade, estágios e analisador

- [ ] 2.1 Implementar `.Critical()` só depois de uma regra (marcador `Step.None`/`Step.Rule`, design D10) e vários `That` como ramos, com o null valendo em execução (design D11); verificar com os Requirements de ensure-pipeline: "Gravidade e interrupção" (só "Critical na regra"), "Cada That é um ramo", "Null em execução depois do NotNull"
- [ ] 2.2 Implementar o `Modify` em cadeias não anuláveis: muda o valor e o tipo, só roda sem crítico anterior do próprio valor, cancelado encerra a cadeia, e a exceção do dev sobe (design D11); verificar com os Requirements de ensure-pipeline: "Modify", "Modify cancelado encerra a cadeia", "Código do usuário sempre sobe" (só "Exceção no Modify"); de ensure-rules: "Gravidade das regras" (só "Regra normal promovida a crítica"), "Regra Filled" (só "O null vira vazio para o resto da cadeia", "Filled muda o tipo"); de ensure-outcomes: "GetOrThrow" (só "Valor válido")
- [ ] 2.3 Implementar o `Modify` em cadeias que podem ser null: recebe o null, e a saída segue a regra de nullability (sobrecargas por `class`/`struct`, design D11); verificar com os Requirements de ensure-pipeline: "Modify recebe null", "Nullability da saída do Modify"
- [ ] 2.4 Implementar o analisador `ENS001` em `src/Ensurance.Analyzers` (design D17), incluído no mesmo pacote NuGet; verificar com os Requirements de ensure-pipeline: "Retorno descartado não compila" e conferindo que o `.nupkg` gerado contém o analisador
- [ ] 2.5 (sem teste) Documentar em `docs/` a armadilha do `Modify` sem `.Critical()` (`Matches` + `int.Parse`, item 17), o `Modify` com null e valor padrão, o que um crítico interrompe (design D14), os vários `That` como ramos (incluindo `NotNull` em `That` separado), o `Filled()` + outra regra sobre null (dois erros), a referência que sai anulável sem `NotNull`, o método genérico que precisa de `where T : class` ou `where T : struct` (design D20) e o `ENS001`

## 3. Ramos: Member, Each, When

- [ ] 3.1 Implementar a normalização interna do texto do seletor (design D1); verificar com testes unitários de cada caso da tabela do D1 (`?.`, `!`, `(x)`, `static`, `(Foo x)`, espaços, corpo sem o parâmetro)
- [ ] 3.2 Implementar o `Member`: ramo independente, caminho que sobe do filho para o pai (design D15), proteção de null do pai, crítico que não sobe (design D12) e o marcador `Step.None` depois dele; verificar com os Requirements de ensure-pipeline: "Member" (só "Membros irmãos acumulam", "Regra composta reaproveita a validação de um tipo"), "Caminho dos membros" (só "Membro simples", "Membro aninhado"), "Todo passo ignora null" (só "Member sobre pai null"), "Inferência de nullability" (só "Tipo inferido no Member"), "Gravidade e interrupção" (só "Crítico para o ramo, irmão continua"), "Crítico de um filho não sobe" (só "Crítico no Member não impede o Modify do pai", "Modify que lê o filho reprovado"), "Modificadores só depois de regras" (só "Critical depois de Member"), "Modify só fora do That"
- [ ] 3.3 Implementar o `Each` (qualquer `IEnumerable<T>`, índice pela ordem de enumeração, sem opções); verificar com os Requirements de ensure-pipeline: "Each", "Caminho dos membros" (só "Item de coleção"), "Coleções aceitas pelo Each", "Todo passo ignora null" (só "Item null numa coleção")
- [ ] 3.4 Implementar o `When` como um `if` sobre o mesmo valor (design D14): predicado sempre avaliado, exceção sobe; verificar com os Requirements de ensure-pipeline: "When", "When não é um ramo", "Código do usuário sempre sobe" (só "Exceção no predicado do When")
- [ ] 3.5 (sem teste) Documentar em `docs/` os ramos, o seletor profundo sem proteção de null (um `Member` por nível), as regras compostas e de tipo inteiro (`Rules<T, N, L>`), o `.Critical()` depois de regra composta e o erro `CS1929` de modificador fora do lugar

## 4. Opções de ramo

- [ ] 4.1 Implementar o lambda de opções do `Ensure` e do `Member` (último parâmetro, opcional) e `o.Critical(Scope)` com herança por valor e `Scope.Disabled`; verificar com os Requirements de ensure-pipeline: "Opções de ramo", "Critical na raiz cancela a cadeia", "Escopo das opções" (só "Critical desligado não rebaixa o NotNull"), "Member" (só "Mesmo membro duas vezes"), "Each sem opções"
- [ ] 4.2 Implementar `o.Name(...)` (substitui o caminho no `Name`, não é herdado, `{Index}` do `Each` mais próximo; design D7); verificar com os Requirements de ensure-pipeline: "Nome do ramo"
- [ ] 4.3 Implementar `o.NoPath(Scope)` (escopo obrigatório, `Name` vazio sem `o.Name`); verificar com os Requirements de ensure-pipeline: "NoPath"

## 5. Mensagens e localização

- [ ] 5.1 Implementar o `Message` do erro, `EnsureMessage` (base aberta), `LiteralMessage`, `WithMessage(EnsureMessage)` e o atalho `WithMessage(string)`, com a mensagem produzida no fim do `That` (design D15); verificar com os Requirements de ensure-pipeline: "Modificadores só depois de regras" (só "WithMessage depois de Each"); de ensure-errors: "Código estável" (só "WithMessage mantém o código"), "WithMessage com texto", "WithMessage em regras críticas por natureza", "Tipos de mensagem", "Mensagem própria do dev" (só "Exceção na implementação própria")
- [ ] 5.2 Implementar o formatador de placeholders próprio (`{Name}`, `{Path}`, `{Value}`, argumentos, formato após `:`, `{{`/`}}`, cultura da mensagem, tolerância a templates malformados, `IFormattable`) e a regra `Max`, usada nos cenários; verificar com os Requirements de ensure-rules: "Comportamento comum das regras" (só "Argumento da regra como placeholder"); de ensure-errors: "Mensagem própria do dev" (só "Implementação própria"), "Placeholders" (só "Argumento formatado", "Chaves literais"), "Placeholders Name e Path" (só "Name e Path com nome informado"), "Formatação tolerante a templates malformados"
- [ ] 5.3 Embutir as tabelas JSON `pt-BR`, `en-US`, `es-ES` e `zh-Hans` (mensagens padrão das regras já existentes, começando com `{Name}`, sem `{Value}`), lidas com `JsonDocument` (design D19), a resolução de cultura com fallback chave por chave e a regra `Length`, usada nos cenários; verificar com os Requirements de ensure-pipeline: "Alocação só no erro"; de ensure-rules: "Comportamento comum das regras" (só "Encadeamento e código do erro"); de ensure-errors: "Modelo de erro", "Código estável" (só "Código igual em culturas diferentes"), "Mensagens padrão", "WithMessage", "Culturas embutidas", "Resolução de cultura e fallback" (só "Mesma língua", "Língua sem tabela")
- [ ] 5.4 Implementar `EnsureMessages.AddJson` (mescla, usuário vence, registro imutável com troca atômica, validação do JSON) e a coleção de testes sem paralelismo que restaura o registro (design D18), usada por todo teste que chama `AddJson`; verificar com os Requirements de ensure-errors: "Resolução de cultura e fallback" (só "Tabela parcial do usuário"), "Tabelas do usuário", "Placeholders Name e Path" (só "Nome vazio por NoPath"), "Registro imutável", "Validação do JSON das tabelas"
- [ ] 5.5 Implementar `LocalizedMessage` e `IMessageSource` (fonte própria substitui o registro global, chave ausente mostra a chave); verificar com os Requirements de ensure-errors: "LocalizedMessage", "Fonte de mensagens"
- [ ] 5.6 Implementar `o.Culture(...)` só nas opções da raiz; verificar com os Requirements de ensure-pipeline: "Cultura da árvore"; de ensure-errors: "Placeholders" (só "Cultura forçada formata os números")
- [ ] 5.7 Implementar `o.Sensitive(Scope)` (escopo obrigatório, `{Value}` vira `***`, herança e `Disabled`); verificar com os Requirements de ensure-pipeline: "Escopo das opções" (só "Herança com Subtree", "Disabled vale para baixo", "Escopo obrigatório"); de ensure-errors: "Mascaramento de dados sensíveis" (só "Value mascarado")
- [ ] 5.8 (sem teste) Documentar em `docs/` as mensagens e a localização (`WithMessage`, `LiteralMessage`/`LocalizedMessage`, implementação própria de `EnsureMessage`, `AddJson`, fallback de culturas, mensagem em campo `static readonly` para não alocar no caminho válido (design D16), placeholders, o `{Name}` que mostra o caminho sem `o.Name`) e as opções de ramo (escopos, alcance exato do `Sensitive`, que só mascara `{Value}` (item 18), e do `NoPath`, com `o.Name` junto)

## 6. Must e At

- [ ] 6.1 Implementar o `Must` (código sem prefixo `Ensure.`, `EnsureMessage` obrigatória (design D16), predicado com o tipo não anulável, `Step.Must`); verificar com os Requirements de ensure-pipeline: "Must no objeto", "Predicados recebem o tipo não anulável", "Ordem dos erros", "Crítico de um filho não sobe" (só "Critical na raiz e erro num filho"); de ensure-rules: "Regra livre Must", "Fora do catálogo da v1" (só "Comparação entre propriedades via Must no pai"); de ensure-errors: "Formatação dos valores", "Mensagem produzida uma vez"
- [ ] 6.2 Implementar `.At(seletor)` só depois de `Must`, sem executar o seletor (design D7); verificar com os Requirements de ensure-pipeline: "At no Must"
- [ ] 6.3 (sem teste) Documentar em `docs/` as regras personalizadas com `Must`, as validações entre campos e o `.At()`

## 7. Resultados e terminais

- [ ] 7.1 Completar o `GetOrThrow()`: `Message` da `EnsureException` com uma linha `Path: mensagem` por erro, `ParamName` do primeiro erro e `GetOrThrow(fabrica)`; verificar com os Requirements de ensure-outcomes: "GetOrThrow" (só "Mensagem da exceção com vários erros", "Todos os erros na exceção"), "GetOrThrow com exceção própria"; de ensure-errors: "Mascaramento de dados sensíveis" (só "Exceção também mascarada")
- [ ] 7.2 Fechar a hierarquia de `EnsureResult<T>`: `IsValid` na base, desconstrução, `Value` só em `Valid<T>`, `Errors` só em `Invalid<T>`, `Invalid` nunca vazio, construtores de `Valid`/`Invalid` não públicos e `EnsureError` com construtor público; verificar com os Requirements de ensure-outcomes: "ToResult e o tipo de resultado" (só "Invalid nunca vazio", "Erro criado à mão", "Invalid não é criado fora da biblioteca"), "Valor inacessível em resultado inválido"
- [ ] 7.3 Implementar `Match` e `ToDictionary()` (agrupado por `Name`, `Name` vazio na chave `""`); verificar com os Requirements de ensure-outcomes: "Match", "ToDictionary"

## 8. Restante do catálogo de regras

> Cada task inclui as mensagens padrão da família nas quatro culturas, com o teste de que todo `Code` embutido tem
> mensagem nas quatro, e verifica também os Requirements "Regras ignoram null", "Argumentos inválidos lançam exceção"
> e "Comportamento comum das regras" (ensure-rules) para as regras da família.

- [ ] 8.1 Regras de null e de igualdade (`Null`, `Equal`, `NotEqual`, `Default`, `NotDefault`); verificar com os Requirements de ensure-rules: "Regras de null" (só "Null exige ausência"), "Regras de igualdade"
- [ ] 8.2 Demais regras de comparação e numéricas, sobre `INumber<T>` e anuláveis (design D4); verificar com os Requirements de ensure-rules: "Regras de comparação" (só "InRangeExclusive", "Comparação com datas")
- [ ] 8.3 `PrecisionScale` e regras booleanas; verificar com os Requirements de ensure-rules: "Regra de precisão decimal", "Argumentos inválidos lançam exceção" (só "Escala maior que a precisão"), "Regras booleanas"
- [ ] 8.4 Demais regras de string: conteúdo, tamanho, prefixo, sufixo e substring; verificar com os Requirements de ensure-rules: "Regras de string: conteúdo e tamanho", "Regras de string: prefixo, sufixo e conteúdo"
- [ ] 8.5 Formatos (`Email`, `CreditCard` com Luhn, `EnumName`); verificar com os Requirements de ensure-rules: "Regras de string: formatos"
- [ ] 8.6 Regras de coleção e a convivência com string (string vence; família `Count` bloqueada com `[Obsolete(error: true)]`, design D2); verificar com os Requirements de ensure-rules: "Regras de coleção", "Regras de coleção sobre string"
- [ ] 8.7 Pertinência (`In` com `ReadOnlySpan<T>`, `T[]` e `IEnumerable<T>`, design D15 e D21), enum (com `Defined()` aceitando combinações em `[Flags]`, design D4) e ponto flutuante; verificar com os Requirements de ensure-rules: "Regras de pertinência", "Argumentos inválidos lançam exceção" (só "Lista null no In"), "Regras de enum", "Regras de ponto flutuante"
- [ ] 8.8 Data e hora (`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `Kind`) e URI; com o catálogo completo, o teste por reflexão de que nenhuma regra recebe seletor de outra propriedade; verificar com os Requirements de ensure-rules: "Regras de data e hora", "Regras de URI", "Fora do catálogo da v1" (só "Sem regra com seletor de outra propriedade")
- [ ] 8.9 (sem teste) Documentar em `docs/` o catálogo de regras e o `NonBacktracking` (e como passar um `Regex` próprio)

## 9. Combine e LINQ

- [ ] 9.1 Implementar o `Combine` fluente (valor + regras + opções, sobrecarga com cadeia inteira, cultura por cadeia, cadeia fechada, tupla de sucesso, limite de 7; design D9); verificar com os Requirements de ensure-outcomes: "Combine fluente", "Cadeia fechada depois do Combine", "Limite do Combine"
- [ ] 9.2 Implementar o `EnsureResult.Combine` estático (até 7 valores); verificar com os Requirements de ensure-outcomes: "Combine estático"
- [ ] 9.3 Implementar `Select`/`SelectMany` sobre `EnsureResult<T>` (para no primeiro inválido; `Ensuring<T, N>` sem query syntax); com a superfície completa, o teste por reflexão de que não há async nem `Map`/`Bind`; verificar com os Requirements de ensure-outcomes: "LINQ", "Fora do escopo dos resultados"
- [ ] 9.4 (sem teste) Documentar em `docs/` o `Combine` (fluente e estático, limite de 7) e a diferença entre o LINQ (para no primeiro erro) e o `Combine` (acumula)

## 10. Desempenho e integração

- [ ] 10.1 (sem teste) Criar o projeto de benchmarks com BenchmarkDotNet (fora da suíte de testes) com cenários de caminho válido (inclusive `Member`/`Each` e opções herdadas, não medidos no protótipo do design D15) e com erro; verificar que `dotnet run -c Release` no projeto executa e reporta alocações
- [ ] 10.2 (sem teste) Escrever os cenários de ponta a ponta do proposal (1 a 13) como testes de integração; verificar que todos passam com `dotnet test`. Não há comportamento novo, então os testes já nascem passando e não cabem no ciclo

## Workflow follow-up

- Confirmar a disponibilidade do ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*` antes de publicar.
- Sincronizar as specs (`openspec sync`) e arquivar a change depois da revisão.
