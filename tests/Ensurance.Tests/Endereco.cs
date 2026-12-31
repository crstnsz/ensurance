namespace Ensurance.Tests;

internal sealed record Endereco
{
    public string Cep { get; init; } = "";

    public string Cidade { get; init; } = "";

    public string? Complemento { get; init; }
}
