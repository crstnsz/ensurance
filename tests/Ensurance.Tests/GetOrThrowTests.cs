namespace Ensurance.Tests;

/// <summary>ensure-outcomes, Requirement: GetOrThrow.</summary>
public sealed class GetOrThrowTests
{
    [Fact]
    public void Valor_valido()
    {
        var nome = " Ana ";

        var value = nome.Ensure().That(n => n.Filled()).Modify(n => n.Trim()).GetOrThrow();

        Assert.Equal("Ana", value);
    }

    [Fact]
    public void Referencia_anulavel_aprovada_devolve_o_valor()
    {
        var codigo = "abc";

        var value = codigo.Ensure().That(x => x.MaxLength(3)).GetOrThrow();

        Assert.Equal("abc", value);
    }

    [Fact]
    public void Referencia_anulavel_reprovada_lanca()
    {
        var codigo = "abcd";

        Action act = () => codigo.Ensure().That(x => x.MaxLength(3)).GetOrThrow();

        AssertThrowsWith("Ensure.MaxLength", act);
    }

    [Fact]
    public void Tipo_valor_anulavel_aprovado_devolve_o_valor()
    {
        int? idade = 30;

        var value = idade.Ensure().That(x => x.Positive()).GetOrThrow();

        Assert.Equal(30, value);
    }

    [Fact]
    public void Tipo_valor_anulavel_reprovado_lanca()
    {
        int? idade = -1;

        Action act = () => idade.Ensure().That(x => x.Positive()).GetOrThrow();

        AssertThrowsWith("Ensure.Positive", act);
    }

    [Fact]
    public void Cadeia_nao_anulavel_reprovada_lanca()
    {
        string? nome = null;

        Action act = () => nome.Ensure().That(x => x.NotNull()).GetOrThrow();

        AssertThrowsWith("Ensure.NotNull", act);
    }

    private static void AssertThrowsWith(string expectedCode, Action act)
    {
        var exception = Assert.Throws<EnsureException>(act);
        var error = Assert.Single(exception.Errors);
        Assert.Equal(expectedCode, error.Code);
    }
}
