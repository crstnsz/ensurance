# Proposal

> Status: **em especificação**. As decisões abaixo foram tomadas na exploração e estão detalhadas nas specs; os
> cenários daqui ilustram a ideia. A API final sai do design.

## Why

Hoje não há uma biblioteca de guard para .NET que seja baseada em extensões, devolva o valor validado
e trate os erros como resultado de primeira classe:

- **Dawn.Guard**: tem a sintaxe certa (extensões, retorna valor, `Member`, `Modify`), mas não recebe mais manutenção.
- **Ensure.That**: é fluente, mas não retorna valor.
- **Ardalis.GuardClauses**: a API é verbosa e não retorna valor.
- **Light.GuardClauses, Throw, Ministry.FluentGuard**: retornam valor, mas só sabem lançar exceção.
- **Shamoradi.Ensuring**: é a proposta mais próxima (vai além de guard clauses, com integração MVC/Minimal APIs). Na
  análise do usuário, a Ensurance é **mais flexível e agrega todos os erros**.

A **Ensurance** (nome do projeto; a pasta ainda se chama `ensure-that`) serve aos dois usos com as mesmas regras: **lançar exceção** (guard clássico) ou
**devolver os erros** (por exemplo, numa API, que responde 400 sem precisar de `try/catch`).

## What Changes

- Entrada por extensão: `valor.Ensure()`. O nome do argumento é capturado com `[CallerArgumentExpression]`, sem `nameof`.
- Regras declaradas num lambda, `.That(x => ...)`, com vocabulário inspirado no Dawn.
- Tipos de passo na cadeia:
  - **Portão** (`NotNull`, `Filled`, `Positive`, `MaxLength`...): valida o valor atual.
  - **Ramo** (`Member`, `Each`): valida um filho de forma independente; o Path cresce (`input.Entrega.Cep`, `input.Itens[3].Preco`).
  - **Condicional** (`When`): aplica regras só se o predicado for verdadeiro.
  - **Livre** (`Must`): predicado arbitrário, inclusive entre campos.
  - **Transformação** (`Modify`): muda o valor e o tipo `T`; só roda se não houver erro **crítico**.
- Nomes:
  - o nome é **sempre o texto exato da chamada** (`CallerArgumentExpression`), sem embelezamento:
    `a.Ensure()` → `"a"`; `(a + 1).Ensure()` → `"a + 1"`. Vale para todas as subchamadas;
  - no `Member`, o nome é o nome do pai + `"."` + o membro, que é o corpo do seletor sem o parâmetro:
    `input.Ensure().That(x => x.Member(i => i.id, id => id.Positive()))` → `"input.id"`.
    Nos aninhados: `"input.Entrega.Cep"`. Se o corpo não começa com o parâmetro (ex.: `x => Calcula(x)`), usa-se o
    corpo inteiro. No `Each`, o índice entra como `[n]`: `"input.Itens[3].Preco"`;
  - a biblioteca não tenta inferir nomes amigáveis. Para expor um campo ao usuário final, o desenvolvedor usa sempre
    `o.Name("...")` e assume a responsabilidade pelo que é mostrado. Segurança: evita expor a sintaxe do código.
- Null:
  - **todo passo ignora null, exceto o `NotNull` e o `Filled`**. `Filled` = `!string.IsNullOrWhiteSpace`: é o
    `NotNull` das strings, crítico por natureza, e torna o tipo não anulável (design D25). Regras, `Member`, `Each`,
    `When` e `Must` não executam sobre um valor atual null (um seletor nunca roda sobre um pai null). Quem quer exigir o valor usa `NotNull()`. Campo sem `NotNull` é opcional: só é validado se vier preenchido;
  - o `NotNull` fica **dentro** do `That`. O tipo não-nulo é inferido pelo retorno do lambda, por um **marcador de
    nullability** (design D3): `Rules<string, MaybeNull, …>` → `NotNull()` → `Rules<string, NotNull, …>`, então `That`
    devolve uma cadeia de `string`. Vale também para `int?` → `int`, sem `Modify`. Para tipos de referência, a entrada
    é sempre tratada como "pode ser null": sem `NotNull`/`Filled`, a saída é anulável (`string` → `string?`);
  - dentro de `Member`, `e.NotNull()` também torna o filho não-nulo para as regras seguintes, sem precisar de um `Required`.
- Estágios fora do lambda: `Modify` é o único passo que fica fora do `That`, porque troca o valor.
  Depois de um `Modify` pode vir outro `That`, que continua validando e **acumula** os erros com os anteriores.
- Gravidade:
  - **Erro crítico**: para o ramo inteiro (se `input` é null, nada mais é testado).
  - **Erro normal**: é registrado e a validação continua, então os erros acumulam.
  - Regras **críticas por natureza** (`NotNull` e `Filled`) são fixas como críticas e não podem ser rebaixadas.
  - As demais são normais por padrão e podem virar críticas na chamada (`.Critical()`).
  - **Cada `That` é um ramo** (item 6 da revisão, decidido em 2026-12-23): um crítico de regra cancela o resto daquele
    `That` e todos os `Modify` seguintes (revisto em 2026-12-24); um `That` antes do próximo `Modify` começa
    normalmente; um `Modify` cancelado encerra a cadeia (não há valor transformado). Um crítico dentro de um `Member`/`Each` para só o ramo do filho; dentro de um `When`,
    que é só um `if`, para o resto do `That`. O `Modify` recebe o null, para
    permitir um valor padrão (`Modify(x => x ?? "padrão")`). `o.Critical()` no `Ensure` cancela a cadeia inteira no primeiro erro.
- Mensagens:
  - personalizáveis por regra na chamada (`.WithMessage(...)`, aplicado à regra anterior), com uma `EnsureMessage`:
    `LiteralMessage`, `LocalizedMessage` ou uma implementação própria do dev;
  - placeholders `{Name}`, `{Path}`, `{Value}` e argumentos da regra (`{Max}`, `{Min}`);
  - `{Name}` lê só o campo `Name` do erro, sem fallback próprio. Como o campo copia o `Path` quando não há
    `o.Name(...)`, a mensagem pode sair `"input.Entrega.Cep é obrigatório"` (custo aceito, ver atrito A). Placeholder vazio vira texto vazio, sem nenhum ajuste: com `NoPath` sem `Name`, a
    mensagem padrão sai `" é obrigatório"`; quem usa `NoPath` informa `o.Name(...)` (item 3 da revisão, decidido em
    2026-12-23);
  - cada erro carrega também um **código estável** (ex.: `"Ensure.MaxLength"`), independente da mensagem;
  - regras críticas por natureza também aceitam mensagem personalizada (só a gravidade delas é fixa).
- **Regra geral: o código do usuário sempre sobe.** Uma exceção lançada em qualquer delegate fornecido pelo usuário
  (`Modify`, `Must`, regras personalizadas, seletor do `Member`, predicado do `When`) propaga e **nunca** vira erro de
  validação. Os erros de validação nascem só das decisões das próprias regras. Isso evita esconder bugs e vazar
  detalhes internos (mensagem/stack) para clientes de API.
- Dados sensíveis:
  - as mensagens padrão não usam `{Value}`;
  - o modelo de erro não carrega o valor tentado;
  - a opção de ramo `o.Sensitive(Scope...)` (ver abaixo) mascara o `{Value}` (`***`) nas mensagens e na exceção.
- Opções de ramo, num lambda separado das regras:
  - `valor.Ensure(o => o.Sensitive(Scope.Subtree).Critical()).That(a => ...)`;
  - `.Member(x => x.Senha, s => s.NotNull().MinLength(8), o => o.Sensitive(Scope.Branch))`: opções **por último** e opcionais;
  - `o.Sensitive(Scope.Branch)` ou `o.Sensitive(Scope.Subtree)`: o ramo (e, com `Subtree`, os filhos) não expõe o valor;
  - `o.Critical()`: **todas** as regras do ramo viram críticas, então o ramo para no primeiro erro e os irmãos continuam
    (`Scope.Subtree` estende isso aos filhos);
  - para ter parte crítica e parte normal na mesma propriedade, chama-se `Member` **duas vezes** (uma com `o.Critical()`,
    outra sem). Os erros das duas chamadas compartilham o mesmo Path. Atenção: `o.Sensitive(...)` precisa ser repetido em cada chamada;
  - `o.Name("senha")`: troca **só o `Name`** do erro (o `Path` continua sendo o do código), sem prefixo do pai. Com `o.Name("cep")` no `Cep`, o
    nome do erro é só `"cep"`, e não `"input.Entrega.cep"`. É o único jeito de ter um nome amigável; o desenvolvedor
    decide o que vale (uma referência na tela ou um nome para o usuário). Não é herdado: filhos sem `Name` mantêm o
    caminho do código (`"input.Entrega.Cep"`).
    Um `PartialName` (troca só o segmento) fica para o futuro, se surgir necessidade.
  - Os modificadores por regra (`.Critical()`, `.WithMessage()`) continuam valendo para a regra anterior.
- Modelo de erro: `{ Name, Path, Message, Code, IsCritical }`.
  - `Path`: sempre os dados de navegação do código (`"input.Entrega.Cep"`), para logs, diagnóstico e para o front
    localizar o campo. Desligá-lo por segurança (`o.NoPath(...)`) fica a critério do dev;
  - `Name`: o nome definido por `o.Name(...)`; sem `Name`, **copia o `Path`** (decidido);
  - `o.NoPath(Scope...)`: devolve o `Path` vazio, para esconder a estrutura interna. Sem `Name` explícito, o `Name`
    também fica vazio.
- Terminais:
  - `.GetOrThrow()` → devolve o valor ou lança `EnsureException : ArgumentException`, com `.Errors`.
    Sobrecarga para exceção própria: `.GetOrThrow(errs => new DominioException(errs))`.
  - `.ToResult()` → o resultado vira um objeto (`Valid<T>` / `Invalid<T>`), que pode ser passado adiante,
    combinado ou tratado com `switch`/`Match`.
  - O `EnsureResult<T>` é **enxuto**: `IsValid`, `GetOrThrow()`, `Match()`, `Combine()`.
    `Value` existe **só** em `Valid<T>` e `Errors` **só** em `Invalid<T>`: a base não expõe nenhum dos dois, então não
    há como ler o valor de um resultado inválido. Sem `Map`/`Bind` no núcleo: não é uma biblioteca de Result.
- Interoperabilidade funcional:
  - LINQ: `Select`/`SelectMany` sobre `EnsureResult<T>`, **no próprio núcleo** (sem pacote separado), para query syntax.
    Semântica padrão de LINQ (para no primeiro erro); para acumular, usa-se `Combine`.
  - LanguageExt (fora do núcleo, opt-in): adaptador em pacote separado (`Ensurance.LanguageExt`), convertendo para os tipos de validação dele.
- Extensibilidade: uma regra nova é só um método de extensão. O autor da regra pode torná-la crítica
  (`r.Must(...).Critical()`). Placeholders com os argumentos de uma regra do dev ficam para depois da v1 (design D22).

## Capabilities

### New Capabilities
- `ensure-pipeline`: entrada `Ensure()`, `That`, tipos de passo (portão, ramo, condicional, livre, transformação), gravidade e Path.
- `ensure-errors`: modelo de erro, códigos, mensagens padrão e personalizadas, placeholders.
- `ensure-outcomes`: terminais (lançar exceção vs. devolver valor ou erros) e o tipo de resultado.
- `ensure-rules`: o catálogo de regras embutidas disponíveis no `That` na v1 (baseado no Dawn.Guard e no FluentValidation),
  com o comportamento comum a todas: null, gravidade, código e mensagem padrão.

### Modified Capabilities
<!-- Nenhuma: o projeto ainda não tem specs. -->

## Impact

- Nome do projeto e dos pacotes: **Ensurance** (`Ensurance`, `Ensurance.AspNetCore`, `Ensurance.Localization`,
  `Ensurance.LanguageExt`). A API continua `valor.Ensure()`, e os códigos continuam com o prefixo `Ensure.`.
  O tipo devolvido por `.Ensure()` se chama **`Ensuring<T>`**, para não coincidir com o namespace `Ensurance`. Confirmar a
  disponibilidade do ID no nuget.org e reservar o prefixo `Ensurance.*` antes de publicar.
- Projeto novo: biblioteca NuGet do núcleo, sem dependências externas, com `net10.0` como TFM e `Directory.Build.props`
  centralizando o TFM e as configurações comuns.
- Pacotes satélite possíveis, **fora da v1** (o núcleo não depende de nenhum):
  - `Ensurance.AspNetCore`: conversão para `ValidationProblem`;
  - `Ensurance.Localization`: `IMessageSource` sobre `IStringLocalizer`;
  - `Ensurance.LanguageExt`: adaptador para os tipos de validação do LanguageExt.

## Open Questions

1. ~~Nullability~~ **Decidido**: `NotNull` dentro do lambda, as regras ignoram null, e o tipo vem do retorno do lambda.
   Tipos-valor (`int?` → `int`): ~~resolvidos com `Modify` explícito depois do `NotNull`~~ **revisado (2026-12-23,
   design D3)**: o marcador de nullability faz o `NotNull()` devolver `int` direto
   (`.That(x => x.NotNull().Positive())`), sem `Modify`.
2. ~~Verbosidade~~ **Decidido (2026-12-07)**: **sem atalho na v1**; a forma é sempre `.Ensure().That(...)`.
   Descartada a sobrecarga `Ensure(regras)`, ambígua com o lambda de opções `Ensure(o => ...)`. Um `EnsureThat(...)`
   separado pode entrar no futuro se o uso pedir (só adiciona, não quebra nada).
3. ~~Validar depois de transformar~~ **Decidido**: sim, `That` depois de `Modify`, acumulando os erros.
   **Decidido**: o `Modify` roda se não houver erro **crítico**; erros normais não o bloqueiam. Quem precisa de garantia
   antes de transformar usa `.Critical()` na regra ou `o.Critical()` no ramo.
   **Decidido** (vale como regra geral para todo delegate do usuário, ver What Changes): uma exceção lançada dentro do `Modify` **sobe** e nunca vira erro de validação. Transformá-la em erro
   esconderia bugs e poderia vazar detalhes internos (mensagem/stack) para o cliente da API, um risco de segurança.
4. ~~`When` após erro~~ **Decidido**: o `When` sempre roda; a biblioteca não cria proteção especial. O usuário resolve com
   os recursos que já existem: colocar o `When` dentro do ramo protegido por um `NotNull` crítico, ou usar `?.` no predicado.
   Uma exceção no predicado sobe (regra geral).
5. ~~Path do `Must`~~ **Decidido (2026-12-23)**: `.At(x => x.Fim)` logo depois do `Must` liga o erro ao campo
   (`Path = "periodo.Fim"`); o seletor do `.At()` não é executado, só o texto dele é usado (cenário 6).
6. ~~Vários argumentos~~ **Decidido** (v1, cenário 8):
   - sintaxe fluente: `nome.Ensure().That(...).Combine(idade, i => i.Min(18)).GetOrThrow()`. O nome de cada valor
     combinado vem de `[CallerArgumentExpression]`; cada valor é um ramo independente e os erros de todos são acumulados;
   - o `Combine` aceita o lambda de opções como último parâmetro (padrão do `Member`):
     `.Combine(senha, s => s.MinLength(8), o => o.Sensitive(Scope.Branch))`;
   - sobrecarga com a cadeia inteira, para quem precisa de `Modify` ou de vários `That`:
     `.Combine(texto.Ensure().That(x => x.NotNull()).Modify(x => x.Trim()).That(x => x.Filled()))`;
   - depois de um `Combine` a cadeia **fecha**: só aceita outro `Combine`, `GetOrThrow()` ou `ToResult()`;
   - o **`EnsureResult.Combine(r1, r2, ...)` estático continua**, para juntar `EnsureResult` já prontos (ex.: factories
     de value objects);
   - **`Ensure.All` deixa de existir**;
   - ~~o limite de valores combinados (7 ou 8) fica para o design~~ **Decidido (2026-12-23)**: **7** (uma tupla sem
     aninhamento); para mais, combina-se resultados já combinados ou valida-se um objeto com `Member`.
7. ~~Regras assíncronas~~ **Decidido**: fora do escopo da v1 (regra de negócio, não guard; cenário 10). Sem `MustAsync`,
   sem terminais `Async`, nenhum `Task` na API. Validação no banco é feita depois, com o valor já garantido. Pode entrar
   numa v2 sem quebrar nada.
8. ~~`switch` exaustivo~~ **Decidido**: o C# exige um `_ =>` com `Valid`/`Invalid` (custo aceito).
   - Descartado o `struct` com `{ IsValid: true }`: é exaustivo, mas expõe `Value` fora do padrão e permite "roubar" o
     valor de um resultado inválido (`r.Value` compila).
   - **Problema levantado pelo usuário**: a decisão registrada em Terminais (base com `IsValid`, `Value`, `Errors`) tem a
     mesma brecha.
   - **Decidido (2026-12-07)**: `Value` **só** em `Valid<T>` e `Errors` **só** em `Invalid<T>`; a base não
     os expõe (princípio: esforço deliberado para que nunca seja possível ler o valor de um resultado inválido). Acesso ao valor só por `is`/`switch` com o tipo, `Match`, `GetOrThrow`, `Combine` ou LINQ. Construtor da
     base `private protected`. O `Match` é o caminho exaustivo; o `_ =>` do `switch` é custo aceito.
     Descartados: `Value` que lança se inválido (trapaça compila) e `TryGet(out ...)` (`int` vira `0` sem aviso).
   - **Decidido**: o `IsValid` **fica** na base. Não dá acesso ao valor nem aos erros, então não reabre a brecha; serve
     para testes, logs e retornos antecipados.
9. ~~Nomes finais~~ **Decidido (2026-12-07)**: **`Modify`** e **`WithMessage`** (nomes conhecidos do Dawn.Guard e do
   FluentValidation, mais fáceis de encontrar). `Select` descartado: já é o LINQ sobre `EnsureResult<T>`, com outra
   semântica (para no primeiro erro), e habilitaria query syntax sobre `Ensuring<T>`. Terminais: `GetOrThrow()` / `ToResult()`.
10. ~~Mensagens e localização~~ (etapas 1–8 todas decididas). **Decidido**: a biblioteca traz as mensagens padrão em **pt-BR, en-US, es-ES e chinês**
    (chinês simplificado: `zh-Hans`, que cobre `zh-CN`/`zh-SG` pela cultura pai; o tradicional, `zh-Hant`, fica para depois). Precisa ser possível traduzir as mensagens do `WithMessage` e adicionar
    tabelas de tradução próprias. Etapas da discussão, em ordem de dependência:
    1. ~~Identidade da mensagem~~ **Decidido**: nas mensagens padrão, a identidade é o `Code`. `.WithMessage("texto")`
       com string é **literal**, mantido como está, sem tradução. Para traduzir, passa-se uma **classe de mensagem
       localizável** que carrega a chave e os demais elementos de localização (ex.: `.WithMessage(new LocalizedMessage("cliente.nome.longo"))`;
       nome e campos a definir nas etapas 4/5).
    2. ~~Culturas embutidas~~ **Decidido**: as mensagens ficam em **arquivos JSON no estilo i18n** (`messages.pt-BR.json`,
       chave → texto). As quatro embutidas vêm como JSON dentro da DLL, e um idioma novo é um arquivo novo no mesmo
       formato, registrado pelo usuário (ex.: `MessageCatalog.AddJson("fr-FR", ...)`). Tudo passa por um único registro
       de tabelas (cultura → chave → texto), lido com `System.Text.Json`, sem dependência nova. A ponte com
       `IStringLocalizer` fica no pacote satélite (etapa 8).
    3. Resolução de cultura. **Decidido**: vale a `CurrentUICulture`. A opção `o.Culture(culture)` existe **só no `Ensure`**
       (raiz) e vale para a árvore inteira daquele `Ensure`; o `Member` não tem essa opção. Ou seja, as opções da raiz
       são um superconjunto das opções de ramo.
       Fallback (**decidido**): chave por chave: cultura exata → culturas pai (.NET) → mesma língua embutida
       (`pt-*` → `pt-BR`, `es-*` → `es-ES`, `zh-*` → `zh-Hans`, `en-*` → `en-US`) → `en-US`. Uma tabela parcial do
       usuário continua tendo as mensagens padrão pelo fallback.
       Formatação (**decidido**; revisto em 2026-12-24, design D15): no **fim do `That`** em que a regra falhou, com a cultura daquele momento; o `Message` já sai como `string`
       pronta. É simples, serializável e não exige guardar argumentos nem o valor tentado.
    4. Tradução do `WithMessage`. **Decidido**:
       - `LocalizedMessage` carrega a chave e, opcionalmente, a **própria tabela/fonte de mensagens**, que pode vir de
         uma factory, de DI ou de outra configuração. Ela não depende só do registro global;
       - chave que não existe em nenhuma tabela: **mostra a própria chave** (`"cliente.nome.longo"`). Nunca quebra, e a
         falta fica visível em testes.
       - ordem de busca (**decidido**): se a `LocalizedMessage` tem fonte própria, ela **substitui** o registro global.
         Busca-se só nela (na cultura exata e nas culturas pai); se não encontrar, mostra a chave. Sem fonte própria, usa o
         registro global. Consequência aceita: uma fonte própria **não enxerga** as mensagens embutidas; quem quiser
         trocar todas configura a própria fonte com todas as chaves;
       - interface proposta: `IMessageSource { bool TryGet(string key, CultureInfo culture, out string template); }`,
         recebida por DI e passada em `new LocalizedMessage(chave, fonte)`. Uma factory fica para o pacote satélite.
       - **sem campo `Fallback`** (decidido): `LocalizedMessage(string Key, IMessageSource? Source = null)`. Quem precisar
         de um texto alternativo implementa na própria fonte.
    5. ~~Tabela de tradução do usuário~~ **Decidido**: `MessageCatalog.AddJson(culture, json)` registra no registro global.
       Registrar uma cultura que já existe **mescla chave por chave, e o usuário vence**: dá para trocar só uma mensagem
       padrão sem copiar o arquivo inteiro. Fontes próprias usam `IMessageSource` (etapa 4).
    6. ~~Formatação~~ **Decidido**:
       - os números e as datas dos placeholders são formatados com **a mesma cultura da mensagem** (a `CurrentUICulture` ou
         a `o.Culture(...)` forçada), para nunca misturar a língua do texto com o formato numérico de outra cultura;
       - sintaxe do `string.Format`: `{Max:N2}`, `{Date:d}`; as chaves literais são escritas como `{{` e `}}`;
       - **sem plural**: as mensagens padrão são escritas para funcionar no singular e no plural. O ICU pode entrar no
         futuro como pacote satélite.
    7. ~~Escopo da configuração~~ **Decidido**: o registro global é **imutável por dentro**; cada `AddJson` monta uma nova
       versão das tabelas e troca a referência atomicamente, e as leituras não usam lock. Nos testes, as mensagens
       personalizadas usam uma `IMessageSource` própria (isolada); **sem** `MessageCatalog.Reset()`.
    8. ~~Ponte com `IStringLocalizer`~~ **Decidido**: um adaptador `IMessageSource` sobre o `IStringLocalizer`, no pacote
       satélite **`Ensurance.Localization`**, separado do `Ensurance.AspNetCore`, porque também é usado fora do ASP.NET
       (ex.: `services.AddEnsuranceLocalization<SharedResources>()`).
11. ~~Pacotes satélite~~ **Decidido**: a v1 é **só o núcleo** `Ensurance` (com o LINQ dentro). `AspNetCore`,
    `Localization` e `LanguageExt` ficam para depois. O caso da API continua coberto: `errors.ToDictionary()` (no núcleo)
    devolve `IDictionary<string, string[]>`, que `Results.ValidationProblem(...)` aceita diretamente. Erros com `Name`
    vazio ficam na chave `""` (decidido).
12. ~~Target framework~~ **Decidido (revisado em 2026-12-23)**: TFM **`net10.0`**, a LTS atual (suporte até novembro de
    2028). O `net8.0` decidido antes foi abandonado: o .NET 8 e o .NET 9 saíram de suporte em 10/11/2026, e não faz
    sentido lançar uma biblioteca nova numa versão sem suporte. Generic math (`INumber<T>`), `RegexOptions.NonBacktracking`,
    `CallerArgumentExpression` e nullability nativos, sem polyfills. .NET Framework fica para o futuro, por conversão, se
    surgir necessidade. O TFM e as configurações comuns ficam centralizados num `Directory.Build.props`, para que a
    migração futura (ex.: `net12.0`, a próxima LTS) seja uma linha.
13. ~~LINQ fail-fast vs. Combine acumulativo~~ **Decidido**: o LINQ segue a semântica padrão (`SelectMany` para no
    primeiro inválido; serve para dependências em sequência). O `Combine` é o caminho para acumular. É uma alternativa
    para quem não usa LanguageExt; a diferença será documentada.
14. ~~Forma do `.Sensitive()`~~ **Decidido**: é uma opção de ramo no `Ensure` e no `Member`, com o lambda de opções
    por último no `Member`. Escopo e desmarcação: ver 16.
15. ~~Name e filhos~~ **Decidido**: o `Name` vale só para os erros do próprio ramo e **não** é herdado. Um filho sem `Name`
    mantém o caminho do código (`"input.Entrega.Cep"`); se o dev quiser um nome amigável para o filho, nomeia o filho.
    ~~Em aberto~~ **Decidido (2026-12-23)**: o `o.Name(...)` aceita `{Index}`, trocado pelo índice do `Each` mais
    próximo (`"itens[{Index}].preco"` → `"itens[3].preco"`); fora de um `Each`, fica literal.

16. ~~Herança de opções~~ **Decidido**:
    - a herança é explícita por opção, com um enum de escopo: `Scope.Branch` (só este ramo) e `Scope.Subtree` (ramo + filhos);
    - nas opções de proteção (`Sensitive`, `NoPath`) o escopo é **obrigatório**, sem padrão: `o.Sensitive(Scope.Subtree)`,
      `o.NoPath(Scope.Branch)`. Quem usa decide conscientemente no primeiro uso;
    - nas demais o padrão é `Scope.Branch`: `o.Critical()` equivale a `o.Critical(Scope.Branch)`, e `o.Critical(Scope.Subtree)`
      deixa a subárvore inteira crítica;
    - um filho desmarca no meio do caminho com um terceiro valor do enum, `Scope.Disabled` (ex.: `o.Sensitive(Scope.Disabled)`),
      sem métodos novos. **Decidido**: vale a decisão mais próxima, para baixo. O `Disabled` desliga este ramo e todos os
      descendentes; quem precisar liga de novo mais abaixo (ex.: `Scope.Subtree` num neto). Enum: `Scope { Branch, Subtree, Disabled }`;
    - `Name` não tem escopo (nunca é herdado);
    - `NoPath` → `Name`: o `Name` copia o `Path` **depois** do `NoPath`, então os dois ficam vazios; só um `o.Name(...)`
      explícito aparece.

## Próximos passos (histórico)

> O ponto de retomada atual fica em **`onde-paramos.md`**. Esta seção é só o histórico.

- ~~Analisar o Shamoradi.Ensuring~~ **Feito**: o usuário concluiu que a Ensurance é mais flexível e agrega todos os erros,
  então seguimos com o projeto próprio.
- ~~Pacotes da v1~~ **Decidido**: só o núcleo.
- ~~Questão 6 (vários argumentos)~~ **Decidido**: `.Combine(valor, regras)` fluente + `EnsureResult.Combine` estático;
  sem `Ensure.All`.
- ~~Questão 7 (assíncronas)~~ **Decidido**: fora da v1.
- ~~Questão 8 (`switch` exaustivo)~~ **Decidido (2026-12-07)**: `Value`/`Errors` só nos filhos, `IsValid` na base.
- ~~Questão 2 (atalho)~~ **Decidido (2026-12-07)**: sem atalho na v1.
- ~~Questão 9 (nomes)~~ **Decidido (2026-12-07)**: `Modify` e `WithMessage`.
- ~~Inconsistência "exceto `NotNull`" sem `Filled`~~ **Corrigido (2026-12-07)** no cenário 4 e no atrito C.
- ~~Specs `ensure-errors` e `ensure-outcomes`~~ **Escritas (2026-12-07)**.
- ~~`ToDictionary` com `Name` vazio~~ **Decidido (2026-12-07)**: erros com `Name` vazio (`NoPath` sem `Name`) ficam na
  chave `""`.
- **Onde paramos (2026-12-07)**: feita uma revisão crítica das quatro specs, registrada em **`review-2026-12-07.md`**
  (27 itens). Retomar pelo "Plano combinado" no fim desse arquivo: ~~(1) correções mecânicas~~ e ~~(2) decisões do
  usuário~~ e ~~(3) design~~ (feitos em 2026-12-23; ver `design.md`, D1–D10). Falta: dividir os Requirements longos e
  escrever as tasks.
- ~~Questões 5 e 15~~ **Decididas (2026-12-23)**: `.At()` no `Must` e `{Index}` no `Name`.
- Specs: `ensure-rules` ✔, `ensure-pipeline` ✔, `ensure-errors` ✔ e `ensure-outcomes` ✔ escritas, aguardando revisão
  do usuário (em `ensure-pipeline`, principalmente os cenários de escopo e de `NoPath`/`Name`).
- ~~Depois: design~~ (feito em 2026-12-23). Próximo: tasks.
- **Onde paramos (2026-12-23)**: segunda revisão crítica, registrada em **`review-2026-12-23.md`** (25 itens + textos
  desatualizados). Retomar pelo "Plano" no fim desse arquivo, começando pela Decisão 1 (valor ausente depois de um
  crítico), antes de implementar as tasks.
- **Ambiente (2026-12-24)**: ciclo com fase REFATORAR, regras de código (estilo funcional, SOLID adaptado,
  complexidade ≤ 9 pelo CA1502), validador independente (agente só leitura, Sonnet) antes do congelar e do verificar,
  commit por task e proteção dos arquivos do ciclo por estado. Críticas ao ambiente que faltam: contexto por task
  (ler só os Requirements citados; uma task por sessão; separar o histórico deste proposal), revisar o peso do ciclo
  depois das primeiras tasks, hook de parada, permissões do `openspec` e verificação de formatação.

## Cenários explorados

> Revisados com todas as decisões aplicadas. Os comentários `ATRITO` marcam os pontos que só apareceram ao juntar tudo
> (ver a lista no fim).

### 1. Guard em construtor (modo exceção)
```csharp
public Cliente(string nome, int idade)
{
    Nome  = nome.Ensure().That(n => n.Filled().MaxLength(100)).GetOrThrow();
    Idade = idade.Ensure().That(i => i.InRange(0, 150)).GetOrThrow();
}
// Cliente("", 200) -> EnsureException na 1ª linha: [ Name="nome", Path="nome", Code="Ensure.Filled" ]
```

### 2. Nullable de referência (`string?` → `string`)
```csharp
string? entrada = ...;
string  nome    = entrada.Ensure().That(n => n.NotNull().Filled()).GetOrThrow();  // string: tipo inferido pelo NotNull
string? apelido = opcional.Ensure().That(a => a.MaxLength(30)).GetOrThrow();      // opcional: null passa, regras ignoram null
```

### 3. Endpoint de API com DTO aninhado (modo erros, sem try/catch)
```csharp
app.MapPost("/pedidos", (PedidoDto input) =>
    input.Ensure(o => o.Name("pedido")).That(p => p
            .NotNull()
            .Member(x => x.ClienteId, id => id.Positive(), o => o.Name("clienteId"))
            .Member(x => x.Entrega, e => e
                .NotNull()
                .Member(x => x.Cep,    c => c.Filled().Matches(@"^\d{8}$"), o => o.Name("entrega.cep"))
                .Member(x => x.Cidade, c => c.Filled(),                     o => o.Name("entrega.cidade")),
                o => o.Name("entrega")))
        .ToResult() switch
        {
            Valid<PedidoDto>(var p)   => Results.Ok(service.Criar(p)),
            Invalid<PedidoDto>(var e) => Results.ValidationProblem(e.ToDictionary()),   // agrupa por Name
            _                         => throw new UnreachableException(),
        });
// ATRITO A: para a API, todo Member precisa de o.Name(...), o que é verboso.
// ATRITO B: o switch exige o "_ =>".
```

### 4. Coleções
```csharp
.Member(x => x.Itens, itens => itens
    .NotEmpty()
    .Each(x => x, item => item   // sem o NotEmpty, bastaria .Each(x => x.Itens, item => ...) (design D26)
        .Member(x => x.Quantidade, q => q.Positive())
        .Member(x => x.Preco,      v => v.GreaterThan(0m))))
// Path: "input.Itens[3].Preco"
// item null: o Member ignora (todo passo ignora null, exceto NotNull e Filled); use item.NotNull() para exigir.
```

### 5. Regra condicional
```csharp
.Member(x => x.Tipo, t => t.Defined())
.When(x => x.Tipo == TipoPessoa.Juridica, pj => pj.Member(x => x.Cnpj, c => c.NotNull().Cnpj()))
.When(x => x.Tipo == TipoPessoa.Fisica,   pf => pf.Member(x => x.Cpf,  c => c.NotNull().Cpf()))
// Tipo inválido: nenhum When casa, só o erro de Defined().
```

### 6. Regra entre campos
```csharp
periodo.Ensure(o => o.Name("Período")).That(p => p
    .NotNull()
    .Member(x => x.Inicio, i => i.NotDefault())
    .Member(x => x.Fim,    f => f.NotDefault())
    .Must(x => x.Fim > x.Inicio, code: "Periodo.Ordem",
          message: new LiteralMessage("{Name}: fim deve ser após o início")))
// Path = "periodo"; com .At(x => x.Fim) depois do Must, Path = "periodo.Fim" (questão 5)
// ATRITO D: placeholder {Name} vs {Path} na mensagem.
```

### 7. Transformar e validar de novo
```csharp
string slug = titulo.Ensure()
    .That(t => t.NotNull())                       // crítico
    .Modify(t => t.Trim().ToLowerInvariant())     // roda: nenhum erro crítico
    .That(t => t.Filled().MaxLength(200))         // valida DEPOIS do Trim: "   " é pego
    .Modify(t => Regex.Replace(t, @"\s+", "-"))
    .GetOrThrow();
```

### 8. Vários argumentos, todos os erros juntos
```csharp
// fluente: validar vários argumentos agora
var (n, i, e) = nome.Ensure().That(x => x.Filled())
    .Combine(idade, x => x.InRange(0, 150))
    .Combine(email, x => x.Email())
    .GetOrThrow();                                // uma exceção com os erros dos três
// Paths: "nome", "idade", "email". Depois de Combine: só Combine, GetOrThrow ou ToResult.

// estático: juntar resultados já prontos
var (cpf, mail) = EnsureResult.Combine(
        Cpf.Create(input.Cpf),                    // EnsureResult<Cpf>
        Email.Create(input.Email))                // EnsureResult<Email>
    .GetOrThrow();
```

### 9. Regra personalizada
```csharp
public static Rules<string, N, Step.Must> Cpf<N, L>(this Rules<string, N, L> r) =>   // design D3/D10
    r.Must(v => CpfValidator.IsValid(v),
           code: "Cpf",                                       // só identifica o erro
           message: new LocalizedMessage("empresa.cpf"));      // obrigatório: a mensagem vem da tabela do dev

MessageCatalog.AddJson("pt-BR", """{ "empresa.cpf": "{Name} não é um CPF válido" }""");

doc.Ensure(o => o.Name("CPF")).That(d => d.NotNull().Cpf())   // sem o.Name: "doc não é um CPF válido"
```

### 10. Regra assíncrona (fora do escopo)
```csharp
// não suportado: unicidade no banco é regra de negócio, não guard
```

### 11. Tipo-valor anulável (`int?` → `int`)
```csharp
int idade = idadeOpcional.Ensure()
    .That(x => x.NotNull().InRange(0, 150))   // NotNull: int? -> int (marcador, design D3); crítico: se null, para aqui
    .GetOrThrow();

string? apelido = entrada.Ensure().That(x => x.MaxLength(30)).GetOrThrow();  // referência sem NotNull: sai string?
```

### 12. Dados sensíveis
```csharp
input.Ensure().That(p => p
    .Member(x => x.Senha, s => s.NotNull().Filled(),          o => o.Sensitive(Scope.Branch).Critical())
    .Member(x => x.Senha, s => s.MinLength(8).Matches(forte), o => o.Sensitive(Scope.Branch))
    .Member(x => x.Cartao, c => c
        .NotNull()
        .Member(x => x.Numero,   n => n.Filled().CreditCard())                          // herda: sensível
        .Member(x => x.Bandeira, b => b.Filled(), o => o.Sensitive(Scope.Disabled))
        .Member(x => x.Cvv,      v => v.Length(3)),                               // herda: sensível
        o => o.Sensitive(Scope.Subtree).NoPath(Scope.Subtree)))
// Cartao e filhos: {Value} -> "***"; Path e Name vazios (NoPath sem Name explícito).
```

### 13. Mensagens localizadas
```csharp
// sem DI: registro global, CurrentUICulture
nome.Ensure().That(n => n.Filled()
    .MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo")))

// com DI: fonte própria (substitui o registro global)
public class ClienteService(IMessageSource fonte)
{
    public EnsureResult<string> Validar(string nome) =>
        nome.Ensure(o => o.Culture("es-ES")).That(n => n
            .MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo", fonte)))
        .ToResult();
}
// chave inexistente -> mostra "cliente.nome.longo"
// {Max} formatado com a mesma cultura da mensagem
```

### Atritos encontrados ao juntar tudo
- **A. Nomear para a API é verboso**: todo `Member` exposto precisa de `o.Name(...)`. Isso é consequência da decisão de
  segurança (a biblioteca não infere nomes amigáveis).
- **B. `switch` exige `_ =>`**: o C# não sabe que só existem `Valid`/`Invalid`.
- ~~C. Null no pai de um `Member`/`Each`~~ **Decidido**: todo passo ignora null, exceto o `NotNull` e o `Filled`.
- ~~D. `{Name}` vs `{Path}`~~ **Decidido**: o `Path` também serve ao front, para localizar o campo. Desligá-lo por
  segurança (`o.NoPath(...)`) é responsabilidade do dev.
- ~~E. Colisão de `Code`~~ (**decidido**): o `Must` **exige** uma mensagem explícita, do tipo `EnsureMessage`
  (**revisado em 2026-12-23**, itens 2 e 20 da revisão): `new LiteralMessage("texto")` ou
  `new LocalizedMessage("chave")`. O tipo explícito evita confundir texto com chave. O tipo base é **aberto**: o dev
  pode implementar a própria tradução de outra fonte, sob a responsabilidade dele (é código do usuário, então uma
  exceção nele sobe). A biblioteca entrega o que o dev indicar. As traduções da biblioteca nunca são usadas para
  especificidades do sistema do usuário: o `Code` só busca mensagem nas regras embutidas.
  Prefixo (**decidido**): os códigos e as chaves das regras embutidas usam o prefixo reservado **`Ensure.`**
  (`Ensure.NotNull`, `Ensure.MaxLength`). Uma chave do dev nunca coincide com uma embutida, e o front distingue a
  origem pelo `code`. Para sobrescrever uma mensagem padrão de propósito, usa-se a chave com o prefixo
  (`AddJson("pt-BR", { "Ensure.NotNull": "..." })`).
