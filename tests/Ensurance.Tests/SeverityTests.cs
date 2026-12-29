namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirement: Gravidade das regras.</summary>
public sealed class SeverityTests
{
    [Fact]
    public void NotNull_para_a_cadeia()
    {
        string? s = null;

        var result = s.Ensure().That(x => x.NotNull().MinLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
        Assert.True(error.IsCritical);
    }

    [Fact]
    public void Regra_normal_promovida_a_critica()
    {
        var texto = "abc";

        // Se o `Modify` rodasse, haveria uma `FormatException`.
        var result = texto.Ensure()
            .That(t => t.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(t => int.Parse(t))
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
        Assert.True(error.IsCritical);
    }
}
