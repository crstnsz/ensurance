namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modify.</summary>
/// <remarks>
/// Nos cenários em que o <c>Modify</c> não é executado, a transformação lançaria uma exceção com o valor reprovado: o
/// resultado sem exceção prova que ela não rodou.
/// </remarks>
public sealed class ModifyTests
{
    [Fact]
    public void Validar_depois_de_transformar()
    {
        var titulo = "   ";

        var result = titulo.Ensure().That(t => t.NotNull()).Modify(t => t.Trim()).That(t => t.Filled()).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Filled", error.Code);
    }

    [Fact]
    public void Transformacao_que_muda_o_tipo()
    {
        string? texto = "30";

        int idade = texto.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => int.Parse(x))
            .That(x => x.InRange(0, 150))
            .GetOrThrow();

        Assert.Equal(30, idade);
    }

    [Fact]
    public void Erro_critico_impede_o_Modify()
    {
        string? texto = null;

        var result = texto.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => int.Parse(x))
            .That(x => x.InRange(0, 150))
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
    }

    [Fact]
    public void Critico_num_That_mais_antigo_impede_o_Modify()
    {
        string? texto = "abc";

        var result = texto.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .That(x => x.MaxLength(9))
            .Modify(x => int.Parse(x))
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void NotNull_num_That_mais_antigo_impede_o_Modify()
    {
        string? nome = null;

        var result = nome.Ensure()
            .That(x => x.NotNull())
            .That(x => x.MinLength(1))
            .Modify(x => x.Trim())
            .ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
    }

    [Fact]
    public void Critico_impede_o_Modify_em_cadeia_de_referencia_anulavel()
    {
        string? texto = "abc";

        var result = texto.Ensure()
            .That(x => x.Matches(@"\A\d+\z").Critical())
            .Modify(x => int.Parse(x!))
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void Critico_impede_o_Modify_que_devolve_tipo_valor_anulavel()
    {
        int? divisor = 0;

        var result = divisor.Ensure().That(x => x.Positive().Critical()).Modify(x => 100 / x).ToResult();

        var invalid = Assert.IsType<Invalid<int?>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Positive", error.Code);
    }
}
