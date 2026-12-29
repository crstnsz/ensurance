namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Null em execução depois do NotNull.</summary>
public sealed class NullAfterNotNullTests
{
    [Fact]
    public void Tipo_valor_null_depois_de_um_NotNull_que_falhou()
    {
        int? idade = null;

        var result = idade.Ensure().That(x => x.NotNull()).That(x => x.Positive()).ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
    }
}
