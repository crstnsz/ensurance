namespace Ensurance.Tests;

/// <summary>ensure-outcomes, Requirement: ToResult e o tipo de resultado.</summary>
public sealed class ToResultTests
{
    [Fact]
    public void Resultado_valido()
    {
        var idade = 30;

        var result = idade.Ensure().That(i => i.InRange(0, 150)).ToResult();

        var valid = Assert.IsType<Valid<int>>(result);
        Assert.Equal(30, valid.Value);
    }

    [Fact]
    public void Resultado_invalido()
    {
        var idade = 200;

        var result = idade.Ensure().That(i => i.InRange(0, 150)).ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.InRange", error.Code);
    }

    [Fact]
    public void Tipo_valor_anulavel_reprovado_vira_Invalid()
    {
        int? idade = -1;

        var result = idade.Ensure().That(i => i.Positive()).ToResult();

        var invalid = Assert.IsType<Invalid<int?>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Positive", error.Code);
    }
}
