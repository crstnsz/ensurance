namespace Ensurance.Tests;

internal sealed record Pedido
{
    public string? Nome { get; init; }

    public string? Apelido { get; init; }

    public int Total { get; init; }

    public Endereco? Entrega { get; init; }

    public Endereco? Cobranca { get; init; }

    public string?[] Itens { get; init; } = [];

    public Linha[] Linhas { get; init; } = [];

    /// <summary>Devolve sempre null, para que um seletor com literais possa falhar num <c>NotNull</c>.</summary>
    public string? Busca(string texto) => null;

    /// <summary>O mesmo que <see cref="Busca(string)"/>, com um literal de caractere antes.</summary>
    public string? Busca(char separador, string texto) => null;
}
