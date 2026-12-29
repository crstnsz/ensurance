---
name: ciclo
description: Implementa uma tarefa do tasks.md de uma change OpenSpec em ciclo TDD controlado — escreve os testes, valida os testes com um revisor independente, congela, escreve o código, refatora contra as regras de código, valida o código com um revisor independente, espera o usuário revisar e liberar, roda os testes, marca a tarefa e faz o commit. Use sempre que for implementar tarefas de uma change (no lugar de editar código direto).
argument-hint: "[change] [tarefa]"
---

# Ciclo TDD por tarefa

Estado atual do ciclo:
!`python3 .claude/ciclo/ciclo.py status`

Argumentos: `$ARGUMENTS` (change e número da tarefa; se faltar, escolha a primeira `- [ ]` do `tasks.md` e diga qual).

Os hooks em `.claude/settings.json` impõem as fases: no VERMELHO o código de produção (`src/**`) fica bloqueado; no
VERDE e no REFATORAR os testes ficam congelados por hash. Não tente contornar (Bash, `sed`, cópia de arquivo): o
`verificar` confere os hashes e recusa a conclusão.

## 1. Entender a tarefa
- **Árvore limpa**: `git status --short` precisa estar vazio (a tarefa anterior terminou com commit). Se não estiver,
  pare e mostre ao usuário o que está pendente.
- **Leia só o que a tarefa precisa** (revelação progressiva; nunca as specs nem o `design.md` inteiros):
  1. A linha da tarefa em `openspec/changes/<change>/tasks.md`.
  2. O índice: `grep -n "^### Requirement:" openspec/changes/<change>/specs/*/spec.md` e
     `grep -n "^### D[0-9]" openspec/changes/<change>/design.md`.
  3. Inteiros, os Requirements citados pela tarefa (do título até o próximo `### `). Um cenário citado: leia o
     Requirement que o contém. As decisões de design citadas (`Dn`).
  4. Pelo índice, os outros Requirements e decisões cujo título indica que tocam a tarefa, em especial os que valem
     para muitas tarefas sem serem citados (ex.: "Todo passo ignora null", "Ordem dos erros", "Gravidade e
     interrupção", "Código do usuário sempre sobe", "Zero alocação no caminho válido").
  Os cenários `WHEN/THEN` são a fonte dos testes.
- Leia as regras de código em `.claude/ciclo/regras-de-codigo.md` (inteiras): valem para o código de produção e para
  os testes.
- Se a tarefa não for testável (documentação, configuração), pare e diga ao usuário: só ele pode rodar
  `concluir-sem-teste`.

## 2. VERMELHO — escrever os testes
1. `python3 .claude/ciclo/ciclo.py iniciar <change> <tarefa>`
2. Escreva testes **só** para o comportamento da tarefa, um por cenário relevante, com nomes que citam o cenário.
   Não escreva código de produção nem stubs em `src/`.
3. Rode `dotnet test` e confirme que falham **pelo motivo certo** (comportamento ausente ou API ainda inexistente),
   não por erro no próprio teste.
4. **Validação dos testes**: rode o validador no momento `TESTES` (seção "Validador"). Os testes ainda podem mudar.

## 3. Congelar
- Só com o validador dos testes APROVADO (ou com os bloqueantes resolvidos pelo usuário).
- `python3 .claude/ciclo/ciclo.py congelar` (roda os testes e exige que falhem).
- Se ele recusar porque os testes passaram, o teste não exercita o comportamento novo: reescreva-o ou reavalie com o
  usuário.

## 4. VERDE — escrever o código
- Implemente o mínimo em `src/` para os testes passarem, seguindo o design.
- Itere com `dotnet test`. Não altere testes. Se concluir que um teste congelado está errado, **pare**, mostre ao
  usuário o teste, o cenário da spec e o porquê, e peça para ele rodar
  `python3 .claude/ciclo/ciclo.py descongelar` (volta ao VERMELHO).
- Depois de 2 tentativas sem progresso no mesmo erro, pare e explique em vez de tentar uma terceira.
- Com os testes passando: `python3 .claude/ciclo/ciclo.py refatorar` (confere os hashes e exige que os testes passem).

## 5. REFATORAR — revisar contra as regras
- Releia `.claude/ciclo/regras-de-codigo.md` e revise **todo** o código de produção que a tarefa criou ou alterou,
  regra por regra. A fase é obrigatória, mesmo quando nada precisa mudar.
- Refatore em passos pequenos, rodando `dotnet test` depois de cada um. O comportamento não muda e os testes
  continuam congelados.
- Se uma regra só puder ser cumprida mudando um teste, **pare** e explique ao usuário (só ele pode `descongelar`).
- Se uma regra entrar em conflito com o design ou com uma spec, **pare** e leve o conflito ao usuário; não escolha
  sozinho.
- **Validação do código**: ao terminar, rode o validador no momento `CÓDIGO` (seção "Validador").

## 6. Revisão do usuário
- Só com o validador do código APROVADO (ou com os bloqueantes resolvidos pelo usuário).
- **Pare antes do `verificar`** e avise que as alterações estão prontas para revisão: tarefa, arquivos alterados
  (`git status --short`), resultado do `dotnet test`, vereditos, sugestões e dúvidas dos validadores. Diga que o ciclo
  aguarda a liberação. O hook de parada lembra do `verificar` nesta fase: responda que a espera é pela revisão do
  usuário e não rode o `verificar`.
- Só a liberação explícita do usuário leva ao passo 7. Pergunta ou comentário não é liberação.
- Se ele pedir ajustes: faça-os ainda no REFATORAR, rode `dotnet test` e pare de novo para revisão. Se o ajuste
  exigir mudar um teste, peça para ele rodar `descongelar`.

## 7. Verificar, marcar e commitar
- Só com a liberação do usuário (passo 6).
- `python3 .claude/ciclo/ciclo.py verificar`: confere os hashes, roda a suíte inteira e marca `- [x]` no `tasks.md`.
- **Commit** (só depois da liberação do passo 6, uma por tarefa): `git add -A` e `git commit` com a mensagem
  `tarefa <número>: <descrição curta da tarefa>`, terminada pela linha de atribuição de commits vigente na sessão.
  O commit inclui o código, os testes, o `tasks.md` marcado e os pareceres. **Nunca** faça push, amend, rebase ou
  commit fora deste passo.
- Relate com evidência: tarefa, hash do commit, testes criados, comando rodado, o resumo da saída
  (aprovados/falhas), o que mudou na refatoração citando a regra (ou "nenhuma mudança", com as regras verificadas), os
  vereditos dos validadores e **todas as sugestões e dúvidas** deles, para o usuário decidir.
- **Uma tarefa por sessão**: termine o relatório com "Para a próxima tarefa, rode `/clear` e depois `/ciclo`." e
  pare. Nunca comece outra tarefa na mesma sessão, mesmo que o usuário peça para seguir: explique que o ciclo é uma
  tarefa por sessão e repita a orientação. Tudo de que a próxima sessão precisa já está fora da conversa (commit,
  `tasks.md` marcado, pareceres).

## Validador (red team)

Um revisor independente, com contexto limpo, em dois momentos: `TESTES` (passo 2.4) e `CÓDIGO` (fim do passo 5).

1. **Pedido**: exatamente este conteúdo, nada mais (sem resumo, explicação, intenção nem opinião: o validador precisa
   formar o próprio juízo):
   ```
   Change: <change>
   Tarefa: <número>
   Momento: <TESTES | CÓDIGO>

   $ git status --short
   <saída bruta>

   $ git diff HEAD
   <saída bruta>

   $ dotnet test   (últimas 60 linhas)
   <saída bruta>
   ```
   As saídas são coladas como saíram, sem cortes além do indicado. O escopo é confiável porque a árvore começou limpa
   no passo 1.
2. **Disparo**: um subagente novo do tipo `validador` (ferramenta `Agent`, `subagent_type: "validador"`, definido em
   `.claude/agents/validador.md`, só com ferramentas de leitura), em primeiro plano. Nunca reaproveite um validador
   anterior (`SendMessage`): cada rodada começa do zero.
3. **Registro**: grave o parecer, sem editar, em
   `openspec/changes/<change>/pareceres/<tarefa>-<testes|codigo>-<rodada>.md` (rodada 1 ou 2).
4. **Tratamento** (no máximo 2 rodadas por momento):
   - APROVADO → siga.
   - REPROVADO na rodada 1 → corrija os bloqueantes com que concorda, dentro da fase (testes no VERMELHO, código no
     REFATORAR), e rode a rodada 2 com um validador novo.
   - REPROVADO na rodada 2, ou um bloqueante de que você discorda, ou um bloqueante que só se resolve mudando um teste
     congelado → **pare** e leve ao usuário: o apontamento, o arquivo de parecer e a sua posição.
   - Sugestões e dúvidas nunca são aplicadas sozinhas: vão para o aviso do passo 6 e o relatório do passo 7.

Para desistir de um ciclo sem marcar a tarefa: `python3 .claude/ciclo/ciclo.py abortar` (e `git status` mostra o que
ficou na árvore, para o usuário decidir).
