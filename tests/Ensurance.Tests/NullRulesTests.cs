namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirement: Regras de null.</summary>
public sealed class NullRulesTests
{
    [Fact]
    public void NotNull_com_string()
    {
        string? s = null;

        var result = s.Ensure().That(x => x.NotNull()).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
    }
}
