namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Gravidade e interrupção.</summary>
public sealed class CriticalInterruptionTests
{
    [Fact]
    public void Critical_na_regra()
    {
        var codigo = "abcde";

        var result = codigo.Ensure().That(x => x.Matches(@"\A\d+\z").Critical().MaxLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
        Assert.True(error.IsCritical);
    }
}
