# Spec Delta

## Purpose

Define o que um erro da Ensurance carrega e como a sua mensagem é produzida: o modelo de erro, os códigos, as mensagens
padrão e personalizadas, os placeholders, a localização (culturas embutidas, tabelas do usuário, fontes próprias) e a
proteção de dados sensíveis.

## ADDED Requirements

### Requirement: Modelo de erro
Cada erro SHALL expor `Name`, `Path`, `Message`, `Code` e `IsCritical`. O erro MUST NOT carregar o valor tentado. O
`Message` MUST sair pronto, como `string`: ele é formatado no fim do `That` em que a regra falhou.

#### Scenario: Campos do erro
- **GIVEN** `nome = ""` e `nome.Ensure().That(n => n.Filled())`
- **WHEN** o resultado é obtido com `ToResult()`
- **THEN** o erro tem `Name = "nome"`, `Path = "nome"`, `Code = "Ensure.Filled"`, `IsCritical = false` e um `Message` preenchido

#### Scenario: Valor tentado não fica no erro
- **GIVEN** `senha = "abc"` e `senha.Ensure().That(s => s.MinLength(8))`
- **WHEN** o erro é serializado
- **THEN** o texto `"abc"` não aparece em nenhum campo do erro

### Requirement: Código estável
O `Code` de um erro SHALL ser independente da mensagem e da cultura. As regras embutidas MUST usar o prefixo reservado
`Ensure.` seguido do nome da regra. Um `.WithMessage(...)` MUST NOT alterar o `Code`.

#### Scenario: Código igual em culturas diferentes
- **GIVEN** a mesma validação `x.MaxLength(3)` falhando com `CurrentUICulture = pt-BR` e depois com `en-US`
- **WHEN** os erros são comparados
- **THEN** os dois têm `Code = "Ensure.MaxLength"` e mensagens diferentes

#### Scenario: WithMessage mantém o código
- **GIVEN** `x.MaxLength(3).WithMessage("curto demais")` falhando
- **WHEN** o erro é obtido
- **THEN** o erro tem `Code = "Ensure.MaxLength"` e `Message = "curto demais"`

### Requirement: Mensagens padrão
Toda regra embutida SHALL ter uma mensagem padrão, identificada pelo seu `Code`. As mensagens padrão MUST NOT usar o
placeholder `{Value}` e MUST ser escritas de forma que funcionem com valores no singular e no plural (não há suporte a
plural).

#### Scenario: Mensagem padrão sem o valor
- **GIVEN** `cpf = "123"` e `x.Length(11)`
- **WHEN** a regra falha com a mensagem padrão
- **THEN** a mensagem não contém `"123"`

### Requirement: WithMessage
`.WithMessage(...)` SHALL substituir a mensagem da regra imediatamente anterior e SHALL receber uma `EnsureMessage`
(ver Requirement: Tipos de mensagem). Um `WithMessage` depois de um `Must` MUST substituir a mensagem do `Must`, sem
caso especial.

#### Scenario: Aplica-se só à regra anterior
- **GIVEN** `x.MinLength(3).MaxLength(5).WithMessage("longo demais")` com `"a"`
- **WHEN** a validação roda
- **THEN** o erro `Ensure.MinLength` tem a mensagem padrão

### Requirement: WithMessage com texto
A sobrecarga `.WithMessage(string)` SHALL existir como atalho, por legibilidade, e MUST equivaler a uma
`LiteralMessage`: o texto é usado literalmente (apenas com os placeholders resolvidos), sem tradução.

#### Scenario: Texto literal não é traduzido
- **GIVEN** `CurrentUICulture = en-US` e `x.Filled().WithMessage("Informe o nome")`
- **WHEN** a regra falha
- **THEN** a mensagem é `"Informe o nome"`

### Requirement: WithMessage em regras críticas por natureza
Regras críticas por natureza (`NotNull`) MUST aceitar `WithMessage`; só a gravidade delas é fixa.

#### Scenario: Mensagem própria no NotNull
- **GIVEN** `x.NotNull().WithMessage("Cliente obrigatório")` com null
- **WHEN** a regra falha
- **THEN** a mensagem é `"Cliente obrigatório"` e o erro continua crítico

### Requirement: Mensagem produzida uma vez
A mensagem de um erro MUST ser produzida uma única vez, no fim do `That`, já com os modificadores aplicados
(`.WithMessage()`, `.Critical()`, `.At()`). Uma mensagem substituída por `WithMessage` MUST NOT ser produzida, e a de uma
regra aprovada também não.

#### Scenario: Mensagem substituída não é produzida
- **GIVEN** um `Must` que falha, com uma `EnsureMessage` do dev que lança `InvalidOperationException`, seguido de `.WithMessage("texto")`
- **WHEN** a validação roda
- **THEN** não há exceção, e a mensagem do erro é `"texto"`

### Requirement: Tipos de mensagem
As mensagens personalizadas SHALL ser representadas pelo tipo base público e **aberto** `EnsureMessage`, que devolve o
template da mensagem para uma cultura. A biblioteca SHALL trazer `LiteralMessage(texto)`, cujo template é o próprio
texto, sem tradução, e `LocalizedMessage(Key, Source = null)`, que busca o texto pela chave (ver Requirement:
LocalizedMessage).

#### Scenario: Literal não é traduzido
- **GIVEN** `CurrentUICulture = en-US` e `x.Filled().WithMessage(new LiteralMessage("Informe o nome"))`
- **WHEN** a regra falha
- **THEN** a mensagem é `"Informe o nome"`

### Requirement: Contrato da EnsureMessage
`EnsureMessage` SHALL ser uma classe abstrata com um único método abstrato, `string GetTemplate(CultureInfo culture)`.

#### Scenario: Cultura recebida
- **GIVEN** `CurrentUICulture = es-ES` e uma `EnsureMessage` do dev que devolve `culture.Name`
- **WHEN** a regra falha com ela no `WithMessage`
- **THEN** a mensagem é `"es-ES"`

### Requirement: Mensagem própria do dev
O dev MAY criar a sua própria implementação de `EnsureMessage` (por exemplo, para traduzir de outra fonte). O template
devolvido MUST passar pela mesma resolução de placeholders. Ela é código do usuário: uma exceção lançada nela MUST
subir. Um template null MUST resultar em `InvalidOperationException`, que sobe.

#### Scenario: Implementação própria
- **GIVEN** uma classe do dev derivada de `EnsureMessage` que devolve `"{Name}: inválido"` para qualquer cultura
- **WHEN** `nome.Ensure(o => o.Name("nome"))` falha em `.Filled().WithMessage(new MinhaMensagem())`
- **THEN** a mensagem é `"nome: inválido"`

#### Scenario: Exceção na implementação própria
- **GIVEN** uma implementação de `EnsureMessage` que lança `InvalidOperationException`
- **WHEN** a regra falha e a mensagem é produzida
- **THEN** a exceção sobe para quem chamou e não vira erro de validação

### Requirement: Placeholders
As mensagens (padrão, literais e localizadas) SHALL aceitar os placeholders `{Name}`, `{Path}`, `{Value}` e os
argumentos da regra (`{Min}`, `{Max}`...). A sintaxe MUST ser a do `string.Format`, inclusive o formato após `:`
(`{Max:N2}`, `{Date:d}`); `{{` e `}}` MUST produzir chaves literais. Números e datas MUST ser formatados com a mesma
cultura da mensagem.

#### Scenario: Argumento formatado
- **GIVEN** `CurrentUICulture = pt-BR` e `x.Max(1500.5m).WithMessage("{Name} deve ser no máximo {Max:N2}")` sobre `preco`
- **WHEN** a regra falha
- **THEN** a mensagem é `"preco deve ser no máximo 1.500,50"`

#### Scenario: Cultura forçada formata os números
- **GIVEN** `CurrentUICulture = pt-BR`, `o.Culture("en-US")` na raiz e o mesmo `WithMessage`
- **WHEN** a regra falha
- **THEN** a mensagem contém `"1,500.50"`

#### Scenario: Chaves literais
- **GIVEN** `.WithMessage("{{Name}} = {Name}")` sobre `nome`
- **WHEN** a regra falha
- **THEN** a mensagem é `"{Name} = nome"`

### Requirement: Placeholders Name e Path
O `{Name}` MUST resolver somente para o campo `Name` do erro, sem regra própria de fallback (é o campo que copia o
`Path` quando não há `o.Name(...)`; ver `ensure-pipeline`, Requirement: Nome do ramo). O `{Path}` MUST resolver para o
campo `Path` do erro. Um placeholder vazio MUST ser substituído por texto vazio, sem nenhum outro ajuste na mensagem
(nem nas padrão).

#### Scenario: Name e Path com nome informado
- **GIVEN** `.Member(x => x.Cep, c => c.Filled().WithMessage("{Name} ({Path}) inválido"), o => o.Name("CEP"))` sob `input`, com `""`
- **WHEN** a regra falha
- **THEN** a mensagem é `"CEP (input.Cep) inválido"`

#### Scenario: Nome vazio por NoPath
- **GIVEN** `CurrentUICulture = pt-BR`, `MessageCatalog.AddJson("pt-BR", """{ "Ensure.NotNull": "{Name} é obrigatório" }""")` e `.Member(x => x.Cep, c => c.NotNull(), o => o.NoPath(Scope.Branch))` com `Cep = null`
- **WHEN** a regra falha
- **THEN** a mensagem é `" é obrigatório"`, sem ajuste (para evitar, informe `o.Name(...)` junto com o `NoPath`)

### Requirement: Formatação tolerante a templates malformados
A formatação MUST NOT lançar exceção por causa do template: um placeholder desconhecido (`{Foo}`) e uma chave solta
(`{` ou `}` sem par) MUST ficar literais na saída, e um formato inválido para o valor (`{Max:XYZ}`) MUST cair para a
formatação sem formato.

#### Scenario: Placeholder desconhecido
- **GIVEN** `x.Filled().WithMessage("{Name} {Foo} inválido")` sobre `nome`
- **WHEN** a regra falha
- **THEN** a mensagem é `"nome {Foo} inválido"`, sem exceção

#### Scenario: Chave solta
- **GIVEN** `x.Filled().WithMessage("use { ou } no {Name}")` sobre `nome`
- **WHEN** a regra falha
- **THEN** a mensagem é `"use { ou } no nome"`, sem exceção

#### Scenario: Formato inválido
- **GIVEN** `CurrentUICulture = en-US` e `x.Max(10m).WithMessage("máx. {Max:XYZ}")`
- **WHEN** a regra falha
- **THEN** a mensagem é `"máx. 10"`, sem exceção

### Requirement: Formatação dos valores
Um `{Value}` (ou argumento) que implementa `IFormattable` MUST ser formatado com `ToString(formato, cultura)`; os demais,
com `ToString()`. Uma exceção lançada pelo `ToString()` de um tipo do usuário MUST subir (regra geral do código do
usuário).

#### Scenario: ToString do usuário lança
- **GIVEN** um tipo do usuário cujo `ToString()` lança `InvalidOperationException`, usado em `{Value}` numa mensagem
- **WHEN** a regra falha e a mensagem é produzida
- **THEN** a `InvalidOperationException` sobe para quem chamou

### Requirement: Mascaramento de dados sensíveis
Num ramo marcado com `o.Sensitive(...)`, o placeholder `{Value}` MUST ser substituído por `***` em todas as mensagens,
inclusive no texto da exceção lançada por `GetOrThrow()`.

#### Scenario: Value mascarado
- **GIVEN** `.Member(x => x.Senha, s => s.MinLength(8).WithMessage("{Value} é curta"), o => o.Sensitive(Scope.Branch))` com `"abc"`
- **WHEN** a regra falha
- **THEN** a mensagem é `"*** é curta"`

#### Scenario: Exceção também mascarada
- **GIVEN** o mesmo ramo e `.GetOrThrow()`
- **WHEN** a `EnsureException` é lançada
- **THEN** nem a `Message` da exceção nem os erros contêm `"abc"`

### Requirement: Culturas embutidas
A biblioteca SHALL trazer as mensagens padrão em `pt-BR`, `en-US`, `es-ES` e `zh-Hans`, como tabelas JSON (chave → texto)
embutidas na DLL e lidas com `System.Text.Json`, sem dependência externa.

#### Scenario: Chinês simplificado pela cultura pai
- **GIVEN** `CurrentUICulture = zh-CN` e `x.Filled()` falhando
- **WHEN** a mensagem é produzida
- **THEN** a mensagem vem da tabela `zh-Hans`

### Requirement: Resolução de cultura e fallback
A cultura da mensagem SHALL ser a `o.Culture(...)` da raiz, se houver, ou a `CurrentUICulture`. A busca MUST ser feita
chave por chave, nesta ordem: cultura exata → culturas pai (.NET) → cultura embutida da mesma língua (`pt-*` → `pt-BR`,
`es-*` → `es-ES`, `zh-*` → `zh-Hans`, `en-*` → `en-US`) → `en-US`.

#### Scenario: Mesma língua
- **GIVEN** `CurrentUICulture = pt-PT` e nenhuma tabela `pt-PT` ou `pt`
- **WHEN** uma regra embutida falha
- **THEN** a mensagem vem da tabela `pt-BR`

#### Scenario: Língua sem tabela
- **GIVEN** `CurrentUICulture = de-DE` e nenhuma tabela alemã
- **WHEN** uma regra embutida falha
- **THEN** a mensagem vem da tabela `en-US`

#### Scenario: Tabela parcial do usuário
- **GIVEN** `MessageCatalog.AddJson("fr-FR", ...)` só com `Ensure.Filled`
- **WHEN** `Ensure.MaxLength` falha com `CurrentUICulture = fr-FR`
- **THEN** a mensagem vem da tabela `en-US`

### Requirement: Globalização invariante
Com a cultura invariante (comum em containers), a mensagem MUST sair em `en-US`, com números e datas na formatação
invariante. A busca nas tabelas MUST usar o nome da cultura, sem criar um `CultureInfo`. Um `o.Culture(...)` com uma
cultura que o ambiente não suporta MUST deixar a `CultureNotFoundException` subir.

#### Scenario: Cultura invariante
- **GIVEN** `CurrentUICulture = CultureInfo.InvariantCulture` e `x.Max(1500.5m)` falhando
- **WHEN** a mensagem é produzida
- **THEN** ela vem da tabela `en-US` e contém `"1500.5"`

### Requirement: Tabelas do usuário
`MessageCatalog.AddJson(cultura, json)` SHALL registrar uma tabela no registro global. Registrar uma cultura já existente
MUST mesclar chave por chave, e a chave do usuário MUST prevalecer.

#### Scenario: Sobrescrever uma mensagem padrão
- **GIVEN** `MessageCatalog.AddJson("pt-BR", """{ "Ensure.NotNull": "{Name} não pode faltar" }""")`
- **WHEN** `cliente.Ensure(o => o.Name("Cliente")).That(c => c.NotNull())` falha em pt-BR
- **THEN** a mensagem é `"Cliente não pode faltar"`
- **AND** sem `o.Name(...)`, a mensagem é `"cliente não pode faltar"` (o nome é o caminho)
- **AND** as demais mensagens padrão pt-BR continuam disponíveis

### Requirement: Registro imutável
O registro global MUST ser imutável por dentro: cada `AddJson` monta uma nova versão e troca a referência
atomicamente, e as leituras MUST NOT usar lock.

#### Scenario: Leitura concorrente
- **GIVEN** validações rodando em várias threads
- **WHEN** um `AddJson` acontece ao mesmo tempo
- **THEN** cada mensagem é resolvida inteira com a versão antiga ou com a nova, nunca com uma tabela parcial
- **AND** mensagens diferentes da mesma validação podem vir de versões diferentes

### Requirement: Validação do JSON das tabelas
O JSON do `AddJson` MUST ser um objeto plano de chave → texto. Um JSON inválido, ou um valor que não é texto, MUST
fazer o próprio `AddJson` lançar uma exceção, e o registro MUST ficar inalterado (nada da tabela inválida é aplicado).

#### Scenario: JSON inválido
- **WHEN** o dev chama `MessageCatalog.AddJson("pt-BR", "{ inválido")`
- **THEN** o `AddJson` lança uma exceção, e as mensagens pt-BR continuam as de antes

#### Scenario: Valor que não é texto
- **WHEN** o dev chama `MessageCatalog.AddJson("pt-BR", """{ "a.b": "ok", "c.d": 42 }""")`
- **THEN** o `AddJson` lança uma exceção, e nem a chave `a.b` é registrada

### Requirement: LocalizedMessage
`LocalizedMessage(Key, Source = null)` SHALL representar uma mensagem traduzível. Sem `Source`, a chave MUST ser buscada no
registro global. Com `Source` (`IMessageSource`), a busca MUST ser feita **somente** nela, na cultura exata e depois nas
culturas pai (`pt-PT` → `pt`), sem cair em `pt-BR` nem em `en-US`.
Se a chave não for encontrada, a mensagem MUST ser a própria chave.

#### Scenario: Registro global
- **GIVEN** `MessageCatalog.AddJson("pt-BR", """{ "cliente.nome.longo": "Nome longo demais" }""")`
- **WHEN** `.MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo"))` falha em pt-BR
- **THEN** a mensagem é `"Nome longo demais"`

#### Scenario: Fonte própria substitui o registro global
- **GIVEN** uma `IMessageSource` própria sem a chave `cliente.nome.longo`, mas o registro global com ela
- **WHEN** a regra falha com `new LocalizedMessage("cliente.nome.longo", fonte)`
- **THEN** a mensagem é `"cliente.nome.longo"`

#### Scenario: Fonte própria só na cultura pai
- **GIVEN** `CurrentUICulture = pt-PT` e uma `IMessageSource` que só tem a chave em `pt-BR` e em `en-US`
- **WHEN** a regra falha com `new LocalizedMessage("cliente.nome.longo", fonte)`
- **THEN** a mensagem é `"cliente.nome.longo"`

#### Scenario: Chave inexistente
- **GIVEN** nenhuma tabela com a chave `empresa.cpf`
- **WHEN** um erro com `new LocalizedMessage("empresa.cpf")` é criado
- **THEN** a mensagem é `"empresa.cpf"` e nenhuma exceção é lançada

### Requirement: Fonte de mensagens
A interface `IMessageSource` SHALL ter o contrato `bool TryGet(string key, CultureInfo culture, out string template)`. O
template devolvido MUST passar pela mesma resolução de placeholders das mensagens embutidas.

#### Scenario: Fonte personalizada
- **GIVEN** uma `IMessageSource` que devolve `"{Name}: máx. {Max}"` para `cliente.nome.longo`
- **WHEN** `nome.Ensure(o => o.Name("nome"))` falha em `.MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo", fonte))`
- **THEN** a mensagem é `"nome: máx. 100"`
