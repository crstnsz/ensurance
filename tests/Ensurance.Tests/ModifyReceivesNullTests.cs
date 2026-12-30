namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modify recebe null.</summary>
public sealed class ModifyReceivesNullTests
{
    [Fact]
    public void Null_vira_valor_padrao()
    {
        string? apelido = null;

        var result = apelido.Ensure().Modify(a => a ?? "sem apelido").That(a => a.MaxLength(30)).ToResult();

        var valid = Assert.IsType<Valid<string>>(result);
        Assert.Equal("sem apelido", valid.Value);
    }

    [Fact]
    public void Null_continua_null()
    {
        string? apelido = null;

        var result = apelido.Ensure().That(a => a.MaxLength(30)).Modify(a => a?.Trim()).ToResult();

        var valid = Assert.IsType<Valid<string>>(result);
        Assert.Null(valid.Value);
    }

    [Fact]
    public void Compilador_avisa_quando_o_null_nao_e_tratado()
        => SnippetCompiler.AssertDiagnostic(
            expectedId: "CS8602",
            parameters: "string? apelido",
            statements: "apelido.Ensure().Modify(a => a.Trim());");
}
