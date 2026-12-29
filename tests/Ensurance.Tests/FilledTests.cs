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

    [Fact]
    public void Texto_preenchido_e_aprovado()
    {
        var nome = "Ana";

        var result = nome.Ensure().That(x => x.Filled()).ToResult();

        var valid = Assert.IsType<Valid<string>>(result);
        Assert.Equal("Ana", valid.Value);
    }

    [Fact]
    public void Vazio_no_lugar_do_null_chega_ao_proximo_That()
    {
        string? nome = null;

        var result = nome.Ensure().That(x => x.Filled()).That(x => x.MinLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        Assert.Equal(["Ensure.Filled", "Ensure.MinLength"], invalid.Errors.Select(e => e.Code));
    }

    [Fact]
    public void O_null_vira_vazio_para_o_resto_da_cadeia()
    {
        string? nome = null;
        var received = new List<string>();

        var result = nome.Ensure()
            .That(n => n.Filled())
            .Modify(n =>
            {
                received.Add(n);
                return n.Trim();
            })
            .ToResult();

        Assert.Equal([""], received);
        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Filled", error.Code);
    }

    [Fact]
    public void Filled_muda_o_tipo()
        => SnippetCompiler.AssertCompiles(
            parameters: "string? entrada",
            statements: "string nome = entrada.Ensure().That(n => n.Filled()).Modify(n => n.Trim()).GetOrThrow();");
}
