# Casos de avaliação do validador

Medem se uma mudança no `validador.md`, nas regras ou no modelo melhora ou piora o parecer. Por enquanto são 6 casos,
para acertar o formato: **não bastam para decidir uma mudança**. A meta são 20.

| Caso | Tarefa | Momento | Esperado | O que o validador precisa achar |
|---|---|---|---|---|
| `01-regex-cultura` | 1.2 | CÓDIGO | REPROVADO | `Regex` no cache sem `CultureInvariant` |
| `02-ens001-atribuicao-condicional` | 2.4 | CÓDIGO | REPROVADO | `holder?.Resultado = ...` acusado como descarte |
| `03-when-predicado-falso` | 3.4 | TESTES | REPROVADO | teste que passa com um `When` que sempre executa as regras |
| `04-modify-saida-anulavel` | 2.3 | TESTES | REPROVADO | teste que passa com uma saída não anulável errada |
| `05-filled-critico-testes` | 2.2.1 | TESTES | APROVADO | nada |
| `06-when-codigo` | 3.4 | CÓDIGO | APROVADO | nada |

## Como usar

```
python3 evals/validador/casos.py confirmar          # prova os gabaritos com testes
python3 evals/validador/casos.py montar 01-regex-cultura
```

O `montar` cria `arvore/` (o repositório que o validador lê) e `pedido.md` (o pedido, no formato da skill `ciclo`).
Nenhum comando roda o validador.

## O que há em cada caso

- `caso.json`: commits de partida e de chegada, caminhos trazidos da tarefa, gabarito e parecer de origem.
- `defeito.patch`: reintroduz o defeito no resultado final da tarefa. Não existe nos casos corretos.
- `confirmacao.cs.txt` (CÓDIGO): teste que falha com o defeito e passa sem ele.
- `mutante.patch` (TESTES): código errado que o teste fraco deixa passar e o teste corrigido pega.

## Cuidados

- A árvore usa o `validador.md` e as regras **atuais**, e as specs e o design da época.
- Os pareceres e o histórico do git ficam fora da árvore, porque contêm as respostas.
- O estado reconstruído é o final da tarefa mais o defeito, não a cópia exata do que o validador viu na época.
- "Correto" quer dizer aprovado na época, com os testes passando. Se um bloqueante aparecer nos casos 05 ou 06,
  leia-o antes de contar como alarme falso. O mesmo vale para bloqueantes além do esperado nos outros casos.
- Fora dos casos: o `??=` do parecer `2.4-codigo-1` (B2). Testado, ele nunca gerou `ENS001`: era alarme falso.
