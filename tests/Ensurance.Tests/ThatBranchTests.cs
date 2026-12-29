namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Cada That é um ramo.</summary>
public sealed class ThatBranchTests
{
    [Fact]
    public void Critical_de_regra_encerra_so_o_That()
    {
        var codigo = "ab";

        var result = codigo.Ensure()
            .That(x => x.Matches(@"\A\d+\z").Critical().MaxLength(1))
            .That(x => x.MinLength(5))
            .ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        Assert.Equal(
            [("Ensure.Matches", true), ("Ensure.MinLength", false)],
            invalid.Errors.Select(e => (e.Code, e.IsCritical)));
    }

    [Fact]
    public void NotNull_em_That_separado()
    {
        string? nome = null;

        var separated = nome.Ensure().That(x => x.NotNull()).That(x => x.Filled()).ToResult();
        var together = nome.Ensure().That(x => x.NotNull().Filled()).ToResult();

        Assert.Equal(
            [("Ensure.NotNull", true), ("Ensure.Filled", false)],
            Assert.IsType<Invalid<string>>(separated).Errors.Select(e => (e.Code, e.IsCritical)));
        Assert.Equal(
            [("Ensure.NotNull", true)],
            Assert.IsType<Invalid<string>>(together).Errors.Select(e => (e.Code, e.IsCritical)));
    }
}
