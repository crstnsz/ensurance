namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Nullability da saída do Modify.</summary>
/// <remarks>
/// O projeto trata warnings como erros: compilar a atribuição a um tipo explícito já prova a parte "sem warning" dos
/// cenários.
/// </remarks>
public sealed class ModifyOutputNullabilityTests
{
    [Fact]
    public void Tipo_valor_com_padrao_sai_nao_anulavel()
    {
        int? idade = null;

        int r = idade.Ensure().Modify(x => x ?? 18).GetOrThrow();

        Assert.Equal(18, r);
    }

    [Fact]
    public void Referencia_com_padrao_precisa_de_NotNull_para_sair_nao_anulavel()
    {
        string? apelido = null;

        string r = apelido.Ensure().Modify(a => a ?? "x").That(a => a.NotNull()).GetOrThrow();

        Assert.Equal("x", r);
        SnippetCompiler.AssertDiagnostic(
            expectedId: "CS8600",
            parameters: "string? apelido",
            statements: """string r = apelido.Ensure().Modify(a => a ?? "x").GetOrThrow();""");
    }

    [Fact]
    public void Referencia_para_tipo_valor_sai_nao_anulavel()
    {
        string? apelido = null;

        int r = apelido.Ensure().Modify(a => a?.Length ?? 0).GetOrThrow();

        Assert.Equal(0, r);
    }

    [Fact]
    public void Referencia_para_tipo_valor_anulavel_sai_anulavel()
    {
        string? apelido = null;

        int? r = apelido.Ensure().Modify(a => a?.Length).That(t => t.Positive()).GetOrThrow();

        Assert.Null(r);
    }

    [Fact]
    public void Tipo_valor_anulavel_continua_anulavel()
    {
        int? idade = null;

        int? r = idade.Ensure().Modify(x => x + 1).That(x => x.Positive()).GetOrThrow();

        Assert.Null(r);
    }

    [Fact]
    public void Tipo_valor_para_referencia_sai_anulavel()
    {
        int? idade = null;

        string? r = idade.Ensure().Modify(x => x?.ToString()).That(t => t.MinLength(1)).GetOrThrow();

        Assert.Null(r);
        SnippetCompiler.AssertDiagnostic(
            expectedId: "CS8600",
            parameters: "int? idade",
            statements: "string r = idade.Ensure().Modify(x => x?.ToString()).GetOrThrow();");
    }

    [Fact]
    public void Tipo_valor_presente_nao_e_trocado_pelo_padrao()
    {
        int? idade = 17;

        int r = idade.Ensure().Modify(x => x ?? 18).GetOrThrow();

        Assert.Equal(17, r);
    }

    [Fact]
    public void Referencia_presente_para_tipo_valor_anulavel_mantem_o_valor()
    {
        string? apelido = "Ana";

        int? r = apelido.Ensure().Modify(a => a?.Length).That(t => t.Positive()).GetOrThrow();

        Assert.Equal(3, r);
    }

    [Fact]
    public void Tipo_valor_anulavel_presente_mantem_o_valor()
    {
        int? idade = 17;

        int? r = idade.Ensure().Modify(x => x + 1).That(x => x.Positive()).GetOrThrow();

        Assert.Equal(18, r);
    }

    [Fact]
    public void Tipo_valor_presente_para_referencia_mantem_o_valor()
    {
        int? idade = 17;

        string? r = idade.Ensure().Modify(x => x?.ToString()).That(t => t.MinLength(1)).GetOrThrow();

        Assert.Equal("17", r);
    }
}
