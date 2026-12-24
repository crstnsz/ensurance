# Tasks

> Cada task é implementada por um ciclo da skill `/ciclo` (testes → falham → congela → código → passam → refatora contra `.claude/ciclo/regras-de-codigo.md` → marca). A
> verificação de cada task é o conjunto de cenários das specs citados nela, transformados em testes. Tasks marcadas
> **(sem teste)** não têm teste automatizado: só o usuário pode concluí-las com `concluir-sem-teste`.
> Os cenários "não compila" usam o helper de compilação com Roslyn criado na task 1.2 (design D8, item 25).
> A documentação vai para `docs/` (guia) e para os XML docs dos métodos públicos, com exemplos.

## 1. Esqueleto e nullability

- [ ] 1.1 Criar `Directory.Build.props` (TFM `net10.0`, nullable habilitado, warnings como erro, complexidade ciclomática ≤ 9 por método em `src/**`: `CodeMetricsConfig.txt` com `CA1502: 9` como `AdditionalFiles` e `dotnet_diagnostic.CA1502.severity = error` no `.editorconfig`; o CA1502 não conta os braços do `switch` de expressão, decidido em 2026-12-23), a solução, `tests/Ensurance.Tests` (xUnit) e `src/Ensurance`, com o esqueleto vertical: `Ensure()` com `[CallerArgumentExpression]`, `That`, `NotNull`, `ToResult()` com `Valid<T>`/`Invalid<T>` e `EnsureError` (`Name`, `Path`, `Code`, `IsCritical`); verificar com o Requirement "Entrada por extensão" (ensure-pipeline), "NotNull com string" (ensure-rules), "Resultado válido" e "Resultado inválido" (ensure-outcomes)
- [ ] 1.2 Implementar os marcadores de nullability (`MaybeNull`/`NotNull`, design D3): entrada de referência sempre `MaybeNull`, tipos-valor `T?`/`T`, `That` escolhendo a saída pelo lambda; criar o helper de testes de compilação com Roslyn; verificar com os Requirements "Inferência de nullability" e "Referência entra como anulável" (ensure-pipeline) e o cenário "NotNull muda o tipo" (ensure-rules)

## 2. Resultados e terminais

- [ ] 2.1 Implementar `GetOrThrow()` e `EnsureException : ArgumentException` (uma linha `Path: mensagem` por erro, `ParamName` do primeiro erro) e `GetOrThrow(fabrica)`; verificar com os Requirements "GetOrThrow" e "GetOrThrow com exceção própria" (ensure-outcomes)
- [ ] 2.2 Fechar a hierarquia de `EnsureResult<T>`: `IsValid` e `Match` na base, `Value` só em `Valid<T>`, `Errors` só em `Invalid<T>`, `Invalid` nunca vazio, construtores de `Valid`/`Invalid` não públicos e `EnsureError` com construtor público; verificar com os Requirements "ToResult e o tipo de resultado", "Valor inacessível em resultado inválido" e "Match" (ensure-outcomes), inclusive os cenários "não compila"
- [ ] 2.3 Implementar `ToDictionary()` (agrupado por `Name`, `Name` vazio na chave `""`); verificar com o Requirement "ToDictionary" (ensure-outcomes)

## 3. Gravidade, estágios e modificadores

- [ ] 3.1 Implementar a gravidade: erros normais acumulam, `.Critical()` logo após uma regra, `NotNull` crítico fixo, ordem de declaração; verificar com os Requirements "Estágio That", "Gravidade e interrupção" (cenário "Critical na regra"), "Ordem dos erros" (sem ramos) (ensure-pipeline) e "Gravidade das regras" (ensure-rules)
- [ ] 3.2 Implementar o marcador de último passo (`Step.None`/`Step.Rule`/`Step.Must`, design D10) restringindo `.Critical()`/`.WithMessage()`; verificar com os cenários "não compila" do Requirement "Modificadores só depois de regras" (os de `Member`/`Each` entram nas tasks 6.1 e 6.4)
- [ ] 3.3 Implementar vários `That` como ramos e o `Modify` (executa sem crítico, muda o tipo, cancelado encerra a cadeia, recebe null; design D11); verificar com os Requirements "Cada That é um ramo", "Modify cancelado encerra a cadeia", "Modify", "Modify recebe null", "Nullability da saída do Modify" e "Null em execução depois do NotNull" (ensure-pipeline)
- [ ] 3.4 Garantir que nenhum delegate do usuário é envolvido em `try/catch` (a exceção sobe) no `Modify` e nas regras personalizadas; verificar com o Requirement "Código do usuário sempre sobe" (ensure-pipeline), cenário "Exceção no Modify" (o do `When` entra na task 6.5)
- [ ] 3.5 (sem teste) Documentar em `docs/` a armadilha do `Modify` sem `.Critical()` (`Matches` + `int.Parse`, item 17) e o comportamento de vários `That` como ramos (incluindo `NotNull` em `That` separado)

## 4. Mensagens e localização

- [ ] 4.1 Implementar `EnsureMessage` (base aberta), `LiteralMessage`, `WithMessage(EnsureMessage)` e o atalho `WithMessage(string)`; verificar com os Requirements "WithMessage", "WithMessage com texto", "WithMessage em regras críticas por natureza", "Tipos de mensagem", "Mensagem própria do dev" e "Código estável" (ensure-errors)
- [ ] 4.2 Implementar o formatador de placeholders próprio (`{Name}`, `{Path}`, `{Value}`, argumentos, formato após `:`, `{{`/`}}`, cultura da mensagem, tolerância a templates malformados, `IFormattable`); verificar com os Requirements "Placeholders", "Placeholders Name e Path", "Formatação tolerante a templates malformados" e "Formatação dos valores" (ensure-errors)
- [ ] 4.3 Embutir as tabelas JSON `pt-BR`, `en-US`, `es-ES` e `zh-Hans` (mensagens padrão das regras já existentes, começando com `{Name}`, sem `{Value}`) e a resolução de cultura com fallback chave por chave; verificar com os Requirements "Modelo de erro", "Mensagens padrão", "Culturas embutidas" e "Resolução de cultura e fallback" (ensure-errors)
- [ ] 4.4 Implementar `EnsureMessages.AddJson` (mescla, usuário vence, registro imutável com troca atômica, validação do JSON); verificar com os Requirements "Tabelas do usuário", "Registro imutável" e "Validação do JSON das tabelas" (ensure-errors)
- [ ] 4.5 Implementar `LocalizedMessage` e `IMessageSource` (fonte própria substitui o registro global, chave ausente mostra a chave); verificar com os Requirements "LocalizedMessage" e "Fonte de mensagens" (ensure-errors)
- [ ] 4.6 Implementar `o.Culture(...)` só nas opções da raiz; verificar com o Requirement "Cultura da árvore" (ensure-pipeline), inclusive "Culture indisponível no Member" ("não compila"), e o cenário "Cultura forçada formata os números" (ensure-errors)
- [ ] 4.7 (sem teste) Documentar em `docs/` mensagens e localização: `WithMessage`, `LiteralMessage`/`LocalizedMessage`, implementação própria de `EnsureMessage`, `AddJson`, fallback de culturas, placeholders e o `{Name}` que mostra o caminho sem `o.Name`

## 5. Regras embutidas

> Cada task inclui as mensagens padrão da família nas quatro culturas e verifica, além dos cenários citados, o
> Requirement "Regras ignoram null" e o "Comportamento comum das regras" (ensure-rules) para as regras da família.

- [ ] 5.1 Regras de null e de igualdade (`Null`, `Equal`, `NotEqual`, `Default`, `NotDefault`); verificar com os Requirements "Regras de null" e "Regras de igualdade" (ensure-rules)
- [ ] 5.2 Regras de comparação e numéricas sobre `INumber<T>` e anuláveis (design D4); verificar com o Requirement "Regras de comparação" (ensure-rules)
- [ ] 5.3 `PrecisionScale` e regras booleanas; verificar com os Requirements "Regra de precisão decimal" e "Regras booleanas" (ensure-rules)
- [ ] 5.4 `Filled` (null vira `""`, erro normal, muda o tipo); verificar com o Requirement "Regra Filled" (ensure-rules), inclusive "Filled sobre null seguido de outra regra"
- [ ] 5.5 Regras de string de conteúdo, tamanho, prefixo, sufixo e substring; verificar com os Requirements "Regras de string: conteúdo e tamanho" e "Regras de string: prefixo, sufixo e conteúdo" (ensure-rules)
- [ ] 5.6 `Matches`/`DoesNotMatch` com `NonBacktracking` para padrão `string`, cache de `Regex` por padrão e `Regex` do dev como está (design D5); verificar com os Requirements "Regras de string: padrão", "Padrão string sem backtracking" e "Regex do dev" (ensure-rules)
- [ ] 5.7 Formatos (`Email`, `CreditCard` com Luhn, `EnumName`); verificar com o Requirement "Regras de string: formatos" (ensure-rules)
- [ ] 5.8 Regras de coleção e a convivência com string (string vence; família `Count` bloqueada com `[Obsolete(error: true)]`, design D2); verificar com os Requirements "Regras de coleção" e "Regras de coleção sobre string" (ensure-rules)
- [ ] 5.9 Pertinência, enum (com `Defined()` aceitando combinações em `[Flags]`) e ponto flutuante; verificar com os Requirements "Regras de pertinência", "Regras de enum" e "Regras de ponto flutuante" (ensure-rules)
- [ ] 5.10 Data e hora (`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `Kind`) e URI; verificar com os Requirements "Regras de data e hora" e "Regras de URI" (ensure-rules)
- [ ] 5.11 Garantir o catálogo fechado da v1 e as mensagens completas: teste por reflexão de que nenhuma regra recebe seletor de outra propriedade e de que todo `Code` embutido tem mensagem nas quatro culturas; verificar com o Requirement "Fora do catálogo da v1" (ensure-rules)
- [ ] 5.12 (sem teste) Documentar em `docs/` o catálogo de regras, o `NonBacktracking` (e como passar um `Regex` próprio), o `Filled()` + outra regra sobre null (dois erros) e a referência que sai anulável sem `NotNull`

## 6. Ramos: Member, Each, When, Must

- [ ] 6.1 Implementar `Member` com a normalização do path a partir do texto do seletor (design D1), ramos independentes, proteção de null do pai e o marcador `Step.None` depois dele; verificar com os Requirements "Member", "Caminho dos membros" e "Todo passo ignora null" (ensure-pipeline), os cenários "Critical depois de Member" e "Modify dentro do Member" ("não compila") e testes unitários da normalização (`?.`, `!`, `(x)`, `static`, `(Foo x)`, espaços, corpo sem o parâmetro)
- [ ] 6.2 Completar a gravidade com ramos (crítico para o ramo, irmãos continuam) e a ordem dos erros em profundidade; verificar com os cenários "Crítico para o ramo, irmão continua" e "Ordem de declaração com ramo no meio" e o Requirement "Crítico de um filho não sobe", menos o cenário "Critical na raiz e erro num filho", que entra na 7.1 (ensure-pipeline; design D12)
- [ ] 6.3 Verificar a regra composta (extensão que aplica vários `Member`s): cenário "Regra composta reaproveita a validação de um tipo" (ensure-pipeline)
- [ ] 6.4 Implementar `Each` (qualquer `IEnumerable`, índice pela ordem de enumeração, sem opções); verificar com os Requirements "Each", "Coleções aceitas pelo Each" e "Each sem opções" e o cenário "WithMessage depois de Each" (ensure-pipeline)
- [ ] 6.5 Implementar `When` (predicado sempre avaliado, exceção sobe); verificar com os Requirements "When" e "When não é um ramo" (design D14) e o cenário "Exceção no predicado do When" (ensure-pipeline)
- [ ] 6.6 Implementar `Must` (código sem prefixo `Ensure.`, mensagem obrigatória, predicado com o tipo não anulável, `Step.Must`); verificar com o Requirement "Regra livre Must" (ensure-rules) e os Requirements "Must no objeto" e "Predicados recebem o tipo não anulável" (ensure-pipeline)
- [ ] 6.7 Implementar `.At(seletor)` só depois de `Must` (sem executar o seletor); verificar com o Requirement "At no Must" (ensure-pipeline)
- [ ] 6.8 (sem teste) Documentar em `docs/` os ramos, o seletor profundo sem proteção de null (um `Member` por nível), regras personalizadas (com `Must`, compostas e de tipo inteiro; `Rules<T, N, L>`), o `.Critical()` depois de regra composta e o erro `CS1929` de modificador fora do lugar

## 7. Opções de ramo

- [ ] 7.1 Implementar o lambda de opções do `Ensure` e do `Member` (último parâmetro, opcional) e `o.Critical(Scope)` com herança e `Scope.Disabled`; verificar com os Requirements "Opções de ramo", "Escopo das opções" (cenários de `Critical`, inclusive "Critical desligado não rebaixa o NotNull") e "Critical na raiz cancela a cadeia" e o cenário "Critical na raiz e erro num filho" (ensure-pipeline)
- [ ] 7.2 Implementar `o.Name(...)` (substitui o caminho, não é herdado, `{Index}` do `Each` mais próximo); verificar com o Requirement "Nome do ramo" (ensure-pipeline)
- [ ] 7.3 Implementar `o.NoPath(Scope)` (escopo obrigatório, `Name` vazio sem `o.Name`); verificar com o Requirement "NoPath" (ensure-pipeline) e o cenário "Nome vazio por NoPath" (ensure-errors)
- [ ] 7.4 Implementar `o.Sensitive(Scope)` (escopo obrigatório, `{Value}` vira `***` nas mensagens e na exceção, herança e `Disabled`); verificar com o Requirement "Mascaramento de dados sensíveis" (ensure-errors) e os cenários "Herança com Subtree", "Disabled vale para baixo" e "Escopo obrigatório" (ensure-pipeline)
- [ ] 7.5 (sem teste) Documentar em `docs/` as opções de ramo, os escopos e o alcance exato do `Sensitive` (só mascara `{Value}`, item 18) e do `NoPath` (informe `o.Name` junto)

## 8. Combine e LINQ

- [ ] 8.1 Implementar o `Combine` fluente (valor + regras + opções, sobrecarga com cadeia inteira, cultura por cadeia, cadeia fechada, tupla de sucesso, limite de 7); verificar com os Requirements "Combine fluente", "Cadeia fechada depois do Combine" e "Limite do Combine" (ensure-outcomes)
- [ ] 8.2 Implementar o `EnsureResult.Combine` estático (até 7); verificar com os Requirements "Combine estático" e "Limite do Combine" (ensure-outcomes)
- [ ] 8.3 Implementar `Select`/`SelectMany` sobre `EnsureResult<T>` (para no primeiro inválido; `Ensuring<T, N>` sem query syntax); verificar com o Requirement "LINQ" (ensure-outcomes)
- [ ] 8.4 Garantir a superfície sem async e sem `Map`/`Bind`: teste por reflexão; verificar com o Requirement "Fora do escopo dos resultados" (ensure-outcomes)
- [ ] 8.5 (sem teste) Documentar em `docs/` o `Combine` (fluente e estático, limite de 7) e a diferença entre o LINQ (para no primeiro erro) e o `Combine` (acumula)

## 9. Desempenho e integração

- [ ] 9.1 Garantir zero alocação no caminho válido (`struct`s, coletor criado no primeiro erro, design D6); verificar com os Requirements "Zero alocação no caminho válido" e "Alocação só no erro" (ensure-pipeline)
- [ ] 9.2 (sem teste) Criar o projeto de benchmarks com BenchmarkDotNet (fora da suíte de testes) com cenários de caminho válido e com erro; verificar que `dotnet run -c Release` no projeto executa e reporta alocações
- [ ] 9.3 Rodar os cenários de ponta a ponta do proposal (1 a 13) como testes de integração; verificar que todos passam com `dotnet test`

## Workflow follow-up

- Confirmar a disponibilidade do ID `Ensurance` no nuget.org e reservar o prefixo `Ensurance.*` antes de publicar.
- Sincronizar as specs (`openspec sync`) e arquivar a change depois da revisão.
