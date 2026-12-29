namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirements: Regras de comparação; Comparação não se aplica a string.</summary>
public sealed class ComparisonRulesTests
{
    [Fact]
    public void InRange_inclusivo()
    {
        var idade = 150;

        var result = idade.Ensure().That(x => x.InRange(0, 150)).ToResult();

        Assert.IsType<Valid<int>>(result);
    }

    [Fact]
    public void Positive_em_decimal()
    {
        var preco = 0m;

        var result = preco.Ensure().That(x => x.Positive()).ToResult();

        var invalid = Assert.IsType<Invalid<decimal>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Positive", error.Code);
    }

    [Fact]
    public void InRange_em_string_bloqueado()
    {
        var diagnostic = SnippetCompiler.AssertDiagnostic(
            expectedId: "CS0619",
            parameters: "string nome",
            statements: """nome.Ensure().That(x => x.InRange("a", "f"));""");

        Assert.Contains("LengthInRange", diagnostic.GetMessage());
    }

    [Fact]
    public void InRange_aceita_o_limite_inferior()
    {
        var idade = 0;

        var result = idade.Ensure().That(x => x.InRange(0, 150)).ToResult();

        Assert.IsType<Valid<int>>(result);
    }
}
