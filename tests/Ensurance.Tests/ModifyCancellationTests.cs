namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirements: Modify cancelado encerra a cadeia; That depois de um Modify cancelado.</summary>
public sealed class ModifyCancellationTests
{
    [Fact]
    public void Modify_cancelado_encerra_a_cadeia()
    {
        var t = "abc";

        // Se o `Modify` rodasse, haveria uma `FormatException`; se o `Positive` rodasse, reprovaria o 0 de `default(int)`.
        var result = t.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => int.Parse(x))
            .That(x => x.Positive())
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void Argumento_invalido_depois_de_um_Modify_cancelado()
    {
        string? t = null;

        var act = () => t.Ensure()
            .That(x => x.NotNull())
            .Modify(x => int.Parse(x))
            .That(x => x.InRange(10, 1))
            .ToResult();

        Assert.ThrowsAny<ArgumentException>(act);
    }

    // `NotNull` e `Filled` são as regras que reprovam o null: só elas mostram se o `That` foi avaliado sem valor.
    [Fact]
    public void NotNull_depois_de_um_Modify_cancelado_nao_gera_erro()
    {
        var t = "abc";

        var result = t.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => x.Trim())
            .That(x => x.NotNull())
            .ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void Filled_depois_de_um_Modify_cancelado_nao_gera_erro()
    {
        var t = "abc";

        var result = t.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => x.Trim())
            .That(x => x.Filled())
            .ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void Segundo_Modify_depois_de_um_cancelado_nao_e_executado()
    {
        string? t = null;

        // Se o segundo `Modify` rodasse, haveria uma `NullReferenceException`.
        var result = t.Ensure()
            .That(x => x.NotNull())
            .Modify(x => x.Trim())
            .Modify(x => x.Length)
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
    }
}
