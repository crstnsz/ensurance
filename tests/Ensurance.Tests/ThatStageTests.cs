namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Estágio That.</summary>
public sealed class ThatStageTests
{
    [Fact]
    public void Varios_erros_normais_acumulados()
    {
        var nome = "a";

        var result = nome.Ensure().That(n => n.MinLength(3).Matches(@"\A\d+\z")).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        Assert.Equal(["Ensure.MinLength", "Ensure.Matches"], invalid.Errors.Select(e => e.Code));
        Assert.All(invalid.Errors, e => Assert.False(e.IsCritical));
    }
}
