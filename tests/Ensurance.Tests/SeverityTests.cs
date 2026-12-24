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
}
