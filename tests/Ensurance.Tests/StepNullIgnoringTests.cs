namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Todo passo ignora null.</summary>
public sealed class StepNullIgnoringTests
{
    [Fact]
    public void Member_sobre_pai_null()
    {
        Pedido? input = null;

        // Se o seletor rodasse, haveria uma `NullReferenceException`.
        var result = input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled())).ToResult();

        var valid = Assert.IsType<Valid<Pedido>>(result);
        Assert.Null(valid.Value);
    }

    [Fact]
    public void Item_null_numa_colecao()
    {
        var item1 = new { Preco = -1 };
        var itens = new[] { item1, null };
        int?[] numeros = [-1, null];

        var referencia = itens.Ensure()
            .That(l => l.Each(x => x, i => i.Member(x => x.Preco, v => v.Positive())))
            .ToResult();
        var anulavel = numeros.Ensure().That(l => l.Each(x => x, i => i.Positive())).ToResult();

        Assert.Equal("itens[0].Preco", Assert.Single(referencia.Errors()).Path);
        Assert.Equal("numeros[0]", Assert.Single(anulavel.Errors()).Path);
    }
}
