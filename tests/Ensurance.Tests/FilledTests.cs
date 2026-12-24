namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirement: Regra Filled.</summary>
public sealed class FilledTests
{
    [Fact]
    public void Filled_com_null()
    {
        string? nome = null;

        // O tipo explícito prova que a cadeia ficou não anulável: com `string?`, a atribuição geraria um warning, que
        // o projeto trata como erro.
        EnsureResult<string> result = nome.Ensure().That(n => n.Filled()).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Filled", error.Code);
        Assert.False(error.IsCritical);
    }

    [Fact]
    public void Filled_sobre_null_seguido_de_outra_regra()
    {
        string? nome = null;

        var result = nome.Ensure().That(x => x.Filled().MinLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        Assert.Equal(["Ensure.Filled", "Ensure.MinLength"], invalid.Errors.Select(e => e.Code));
    }

    [Fact]
    public void Filled_com_espacos()
    {
        var nome = "   ";

        var result = nome.Ensure().That(x => x.Filled()).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Filled", error.Code);
    }

    [Fact]
    public void Parar_no_null_com_NotNull()
    {
        string? nome = null;

        var result = nome.Ensure().That(x => x.NotNull().Filled().MinLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
        Assert.True(error.IsCritical);
    }
}
