# Spec Delta

## Purpose

Define o que um erro da Ensurance carrega e como a sua mensagem é produzida: o modelo de erro, os códigos, as mensagens
padrão e personalizadas, os placeholders, a localização (culturas embutidas, tabelas do usuário, fontes próprias) e a
proteção de dados sensíveis.

## ADDED Requirements

### Requirement: Modelo de erro
Cada erro SHALL expor `Name`, `Path`, `Message`, `Code` e `IsCritical`. O erro MUST NOT carregar o valor tentado. O
`Message` MUST sair pronto, como `string`, no momento em que o erro é criado.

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
`.WithMessage(...)` SHALL substituir a mensagem da regra imediatamente anterior. Com `string`, o texto MUST ser usado
literalmente (apenas com os placeholders resolvidos), sem tradução. Com `LocalizedMessage`, o texto MUST ser buscado pela
chave (ver Requirement: LocalizedMessage). Regras críticas por natureza (`NotNull`) MUST aceitar `WithMessage`; só a
gravidade delas é fixa.

#### Scenario: Aplica-se só à regra anterior
- **GIVEN** `x.MinLength(3).MaxLength(5).WithMessage("longo demais")` com `"a"`
- **WHEN** a validação roda
- **THEN** o erro `Ensure.MinLength` tem a mensagem padrão

#### Scenario: Texto literal não é traduzido
- **GIVEN** `CurrentUICulture = en-US` e `x.Filled().WithMessage("Informe o nome")`
- **WHEN** a regra falha
- **THEN** a mensagem é `"Informe o nome"`

#### Scenario: Mensagem própria no NotNull
- **GIVEN** `x.NotNull().WithMessage("Cliente obrigatório")` com null
- **WHEN** a regra falha
- **THEN** a mensagem é `"Cliente obrigatório"` e o erro continua crítico

### Requirement: Placeholders
As mensagens (padrão, literais e localizadas) SHALL aceitar os placeholders `{Name}`, `{Path}`, `{Value}` e os
argumentos da regra (`{Min}`, `{Max}`...). A sintaxe MUST ser a do `string.Format`, inclusive o formato após `:`
(`{Max:N2}`, `{Date:d}`); `{{` e `}}` MUST produzir chaves literais. Números e datas MUST ser formatados com a mesma cultura
da mensagem.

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
- **GIVEN** `EnsureMessages.AddJson("fr-FR", ...)` só com `Ensure.Filled`
- **WHEN** `Ensure.MaxLength` falha com `CurrentUICulture = fr-FR`
- **THEN** a mensagem vem da tabela `en-US`

### Requirement: Tabelas do usuário
`EnsureMessages.AddJson(cultura, json)` SHALL registrar uma tabela no registro global. Registrar uma cultura já existente
MUST mesclar chave por chave, e a chave do usuário MUST prevalecer. O registro MUST ser imutável por dentro: cada
`AddJson` monta uma nova versão e troca a referência atomicamente, e as leituras MUST NOT usar lock.

#### Scenario: Sobrescrever uma mensagem padrão
- **GIVEN** `EnsureMessages.AddJson("pt-BR", """{ "Ensure.NotNull": "{Name} é obrigatório" }""")`
- **WHEN** `cliente.Ensure().That(c => c.NotNull())` falha em pt-BR
- **THEN** a mensagem é `"cliente é obrigatório"`
- **AND** as demais mensagens padrão pt-BR continuam disponíveis

#### Scenario: Leitura concorrente
- **GIVEN** validações rodando em várias threads
- **WHEN** um `AddJson` acontece ao mesmo tempo
- **THEN** cada mensagem é resolvida inteira com a versão antiga ou com a nova, nunca com uma tabela parcial
- **AND** mensagens diferentes da mesma validação podem vir de versões diferentes

### Requirement: LocalizedMessage
`LocalizedMessage(Key, Source = null)` SHALL representar uma mensagem traduzível. Sem `Source`, a chave MUST ser buscada no
registro global. Com `Source` (`IMessageSource`), a busca MUST ser feita **somente** nela, com a mesma cadeia de culturas.
Se a chave não for encontrada, a mensagem MUST ser a própria chave.

#### Scenario: Registro global
- **GIVEN** `EnsureMessages.AddJson("pt-BR", """{ "cliente.nome.longo": "Nome longo demais" }""")`
- **WHEN** `.MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo"))` falha em pt-BR
- **THEN** a mensagem é `"Nome longo demais"`

#### Scenario: Fonte própria substitui o registro global
- **GIVEN** uma `IMessageSource` própria sem a chave `cliente.nome.longo`, mas o registro global com ela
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
- **WHEN** `nome` falha em `.MaxLength(100).WithMessage(new LocalizedMessage("cliente.nome.longo", fonte))`
- **THEN** a mensagem é `"nome: máx. 100"`
