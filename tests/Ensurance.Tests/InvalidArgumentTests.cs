using System.Text.RegularExpressions;

namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirement: Argumentos inválidos lançam exceção.</summary>
public sealed class InvalidArgumentTests
{
    [Fact]
    public void Argumento_invalido_com_valor_null()
    {
        string? apelido = null;

        var act = () => apelido.Ensure().That(a => a.MinLength(-1)).ToResult();

        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Argumento_invalido_depois_de_um_critico()
    {
        string? nome = null;

        var act = () => nome.Ensure().That(n => n.NotNull().MaxLength(-1)).ToResult();

        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Intervalo_invertido()
    {
        var idade = 5;

        var act = () => idade.Ensure().That(x => x.InRange(10, 1)).ToResult();

        Assert.ThrowsAny<ArgumentException>(act);
    }

    // O `ParamName` prova que a exceção é da regra: o cache de `Regex` também recusa null, mas com o nome `key`.
    [Fact]
    public void Matches_com_string_null()
    {
        string? texto = null;
        string? pattern = null;

        var act = () => texto.Ensure().That(x => x.Matches(pattern!)).ToResult();

        Assert.Throws<ArgumentNullException>("pattern", act);
    }

    [Fact]
    public void Matches_com_Regex_null()
    {
        string? texto = null;
        Regex? pattern = null;

        var act = () => texto.Ensure().That(x => x.Matches(pattern!)).ToResult();

        Assert.Throws<ArgumentNullException>("pattern", act);
    }

    [Fact]
    public void DoesNotMatch_com_string_null()
    {
        string? texto = null;
        string? pattern = null;

        var act = () => texto.Ensure().That(x => x.DoesNotMatch(pattern!)).ToResult();

        Assert.Throws<ArgumentNullException>("pattern", act);
    }

    [Fact]
    public void DoesNotMatch_com_Regex_null()
    {
        string? texto = null;
        Regex? pattern = null;

        var act = () => texto.Ensure().That(x => x.DoesNotMatch(pattern!)).ToResult();

        Assert.Throws<ArgumentNullException>("pattern", act);
    }
}
