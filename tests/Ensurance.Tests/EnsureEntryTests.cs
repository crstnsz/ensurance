namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Entrada por extensão.</summary>
public sealed class EnsureEntryTests
{
    [Fact]
    public void Nome_de_variavel()
    {
        Cliente? cliente = null;

        var result = cliente.Ensure().That(c => c.NotNull()).ToResult();

        var invalid = Assert.IsType<Invalid<Cliente>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("cliente", error.Path);
    }

    [Fact]
    public void Nome_de_expressao()
    {
        var a = -5;

        var result = (a + 1).Ensure().That(x => x.Positive()).ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("a + 1", error.Path);
    }

    private sealed record Cliente;
}
