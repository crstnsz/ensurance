namespace Ensurance.Tests;

/// <summary>ensure-rules, Requirement: Regras ignoram null.</summary>
public sealed class NullIgnoringTests
{
    [Fact]
    public void Campo_opcional()
    {
        string? apelido = null;

        var result = apelido.Ensure().That(a => a.MinLength(3).Matches(@"\A[a-z]+\z")).ToResult();

        var valid = Assert.IsType<Valid<string>>(result);
        Assert.Null(valid.Value);
    }

    [Fact]
    public void Tipo_valor_anulavel()
    {
        int? idade = null;

        var result = idade.Ensure().That(i => i.Positive()).ToResult();

        var valid = Assert.IsType<Valid<int?>>(result);
        Assert.Null(valid.Value);
    }
}
