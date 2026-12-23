---
name: ciclo
description: Implementa uma tarefa do tasks.md de uma change OpenSpec em ciclo TDD controlado — escreve os testes, confirma que falham, congela os testes, escreve o código, roda os testes e marca a tarefa. Use sempre que for implementar tarefas de uma change (no lugar de editar código direto).
argument-hint: "[change] [tarefa]"
---

# Ciclo TDD por tarefa

Estado atual do ciclo:
!`python3 .claude/ciclo/ciclo.py status`

Argumentos: `$ARGUMENTS` (change e número da tarefa; se faltar, escolha a primeira `- [ ]` do `tasks.md` e diga qual).

Os hooks em `.claude/settings.json` impõem as fases: no VERMELHO o código de produção (`src/**`) fica bloqueado; no
VERDE os testes ficam congelados por hash. Não tente contornar (Bash, `sed`, cópia de arquivo): o `verificar` confere
os hashes e recusa a conclusão.

## 1. Entender a tarefa
- Leia a tarefa no `openspec/changes/<change>/tasks.md`, o `design.md` e os cenários das specs (`specs/*/spec.md`)
  que ela cobre. Os cenários `WHEN/THEN` são a fonte dos testes.
- Se a tarefa não for testável (documentação, configuração), pare e diga ao usuário: só ele pode rodar
  `concluir-sem-teste`.

## 2. VERMELHO — escrever os testes
1. `python3 .claude/ciclo/ciclo.py iniciar <change> <tarefa>`
2. Escreva testes **só** para o comportamento da tarefa, um por cenário relevante, com nomes que citam o cenário.
   Não escreva código de produção nem stubs em `src/`.
3. Rode `dotnet test` e confirme que falham **pelo motivo certo** (comportamento ausente ou API ainda inexistente),
   não por erro no próprio teste.

## 3. Congelar
- `python3 .claude/ciclo/ciclo.py congelar` (roda os testes e exige que falhem).
- Se ele recusar porque os testes passaram, o teste não exercita o comportamento novo: reescreva-o ou reavalie com o
  usuário.

## 4. VERDE — escrever o código
- Implemente o mínimo em `src/` para os testes passarem, seguindo o design.
- Itere com `dotnet test`. Não altere testes. Se concluir que um teste congelado está errado, **pare**, mostre ao
  usuário o teste, o cenário da spec e o porquê, e peça para ele rodar
  `python3 .claude/ciclo/ciclo.py descongelar` (volta ao VERMELHO).
- Depois de 2 tentativas sem progresso no mesmo erro, pare e explique em vez de tentar uma terceira.

## 5. Verificar e marcar
- `python3 .claude/ciclo/ciclo.py verificar`: confere os hashes, roda a suíte inteira e marca `- [x]` no `tasks.md`.
- Relate com evidência: tarefa, testes criados, comando rodado e o resumo da saída (aprovados/falhas).
- Pergunte se segue para a próxima tarefa; não emende ciclos sem o usuário pedir.

Para desistir de um ciclo sem marcar a tarefa: `python3 .claude/ciclo/ciclo.py abortar`.
